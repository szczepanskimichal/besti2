using besti2.Application.Businesses;
using besti2.Application.Common;
using besti2.Application.Email;
using besti2.Application.Geocoding;
using besti2.Application.Images;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// webBaseUrl = address of the Next.js site, used in the confirmation link;
// registry = Brønnøysund (null in tests that do not need it);
// adminEmail = where BESTI gets the approval link for a new business (no mail when null);
// imageStorage = where the logo and gallery files are deleted with the business (null in tests that do not need it)
public class BusinessRegistrationService(
    AppDbContext dbContext,
    UserManager<AppUser> userManager,
    IGeocodingService geocoding,
    IEmailService emailService,
    string webBaseUrl,
    IBusinessRegistry? registry = null,
    string? adminEmail = null,
    MailLimiter? mailLimiter = null,
    IImageStorage? imageStorage = null)
    : IBusinessRegistrationService
{
    private readonly MailLimiter limiter = mailLimiter ?? new MailLimiter();

    public async Task<RegisterBusinessResult> RegisterAsync(RegisterBusinessRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Check the input
        if (string.IsNullOrWhiteSpace(request.Email)
            || !request.Email.Contains('@')
            || request.Email.Length > 250)
        {
            return new RegisterBusinessResult(false, "Skriv inn en gyldig e-postadresse for innlogging.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return new RegisterBusinessResult(false, "Velg et passord.");
        }

        var checkedInput = await CheckBusinessAsync(request, cancellationToken);
        if (checkedInput.Error is not null)
        {
            return new RegisterBusinessResult(false, checkedInput.Error);
        }

        // Check the password first, so a weak one never starts saving anything
        foreach (var validator in userManager.PasswordValidators)
        {
            var check = await validator.ValidateAsync(userManager, new AppUser(), request.Password);
            if (!check.Succeeded)
            {
                return new RegisterBusinessResult(false,
                    "Passordet må ha minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.");
            }
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (checkedInput.ContactEmail == email)
        {
            return new RegisterBusinessResult(false,
                "Bruk en annen e-post til kunder enn den du logger inn med, eller la feltet stå tomt.");
        }

        // Checked before the old registration is removed below, because that makes the link already sent stop working
        if (!limiter.TryReserve(email))
        {
            return new RegisterBusinessResult(false, MailLimiter.TryLaterMessage);
        }

        // An earlier registration that was never confirmed (lost mail, expired link, or someone else
        // using this org number or e-mail) must not block a new one: it is removed first
        await RemoveUnconfirmedRegistrationsAsync(checkedInput.OrgNumber, email, cancellationToken);

        var taken = await OrgNumberTakenAsync(checkedInput.OrgNumber, cancellationToken);
        if (taken is not null)
        {
            return new RegisterBusinessResult(false, taken);
        }

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return new RegisterBusinessResult(false, "E-postadressen er allerede i bruk.");
        }

        // All or nothing: business, owner account, employee and opening hours are saved together
        // (the in-memory test database has no transactions)
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // 2. Save the business
        var business = await NewBusinessAsync(request, checkedInput, cancellationToken);
        dbContext.Businesses.Add(business);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Two registrations with the same org number at the same moment: the second one stops here
            return new RegisterBusinessResult(false, "Denne bedriften er allerede registrert.");
        }

        // 3. Create the owner account linked to the business
        // The owner must confirm the email before logging in (link in the mail at the end)
        var user = new AppUser
        {
            UserName = email, Email = email, BusinessId = business.Id, CreatedUtc = DateTime.UtcNow
        };
        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            // Nothing is kept: the transaction is never committed
            return new RegisterBusinessResult(false, "Kunne ikke opprette kontoen. Prøv igjen.");
        }

        // 4. Defaults so the business is bookable right away: owner as employee, Mon-Fri 09-17
        AddDefaults(business);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        await TrySendConfirmationAsync(user, cancellationToken);
        return new RegisterBusinessResult(true);
    }

    // "Fortsett med Google" on /registrer-bedrift: the person is already logged in with a confirmed e-mail, so the
    // business is added to that account and goes straight to BESTI's approval (no confirmation mail). Only for an
    // account that has never been used as a customer account (its bookings would disappear from Min BESTI)
    public async Task<RegisterBusinessResult> RegisterForAccountAsync(string userId, RegisterBusinessRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new RegisterBusinessResult(false, "Logg inn på nytt og prøv igjen.");
        }

        if (user.BusinessId is not null)
        {
            return new RegisterBusinessResult(false, "Denne kontoen har allerede en bedrift.");
        }

        if (!user.EmailConfirmed)
        {
            return new RegisterBusinessResult(false, "Bekreft e-postadressen din først.");
        }

        if (await dbContext.Bookings.AnyAsync(b => b.CustomerUserId == userId, cancellationToken)
            || await dbContext.BookingInvites.AnyAsync(i => i.InviterUserId == userId, cancellationToken)
            || await dbContext.Reviews.AnyAsync(r => r.CustomerUserId == userId, cancellationToken))
        {
            return new RegisterBusinessResult(false,
                "Denne kontoen brukes allerede til å bestille timer. Registrer bedriften med en annen e-post.");
        }

        var checkedInput = await CheckBusinessAsync(request, cancellationToken);
        if (checkedInput.Error is not null)
        {
            return new RegisterBusinessResult(false, checkedInput.Error);
        }

        var email = user.Email!.ToLowerInvariant();
        if (checkedInput.ContactEmail == email)
        {
            return new RegisterBusinessResult(false,
                "Bruk en annen e-post til kunder enn den du logger inn med, eller la feltet stå tomt.");
        }

        await RemoveUnconfirmedRegistrationsAsync(checkedInput.OrgNumber, email, cancellationToken);
        var taken = await OrgNumberTakenAsync(checkedInput.OrgNumber, cancellationToken);
        if (taken is not null)
        {
            return new RegisterBusinessResult(false, taken);
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var business = await NewBusinessAsync(request, checkedInput, cancellationToken);
        dbContext.Businesses.Add(business);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return new RegisterBusinessResult(false, "Denne bedriften er allerede registrert.");
        }

        user.BusinessId = business.Id;
        if (!(await userManager.UpdateAsync(user)).Succeeded)
        {
            return new RegisterBusinessResult(false, "Kunne ikke opprette bedriften. Prøv igjen.");
        }

        AddDefaults(business);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        // The e-mail is already confirmed: BESTI gets the approval link at once
        await ShowBusinessOfOwnerAsync(user.Id, cancellationToken);
        return new RegisterBusinessResult(true);
    }

    private sealed record CheckedBusiness(
        string? Error,
        BusinessCategory Category = default,
        DateTime? VerifiedUtc = null,
        string? ContactEmail = null,
        string? OrgNumber = null);

    // "adresse, postnummer og by"
    private static string JoinNorwegian(IReadOnlyList<string> parts) =>
        parts.Count == 1 ? parts[0] : $"{string.Join(", ", parts.Take(parts.Count - 1))} og {parts[^1]}";

    // The business part of the sign-up form, the same with a password or with Google
    private async Task<CheckedBusiness> CheckBusinessAsync(RegisterBusinessRequest request,
        CancellationToken cancellationToken)
    {
        // Name exactly what is missing, so the owner knows which field to fill in
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(request.BusinessName)) missing.Add("navn på siden");
        if (string.IsNullOrWhiteSpace(request.Address)) missing.Add("adresse");
        if (string.IsNullOrWhiteSpace(request.PostalCode)) missing.Add("postnummer");
        if (string.IsNullOrWhiteSpace(request.City)) missing.Add("by");
        if (string.IsNullOrWhiteSpace(request.Phone)) missing.Add("telefon");
        if (missing.Count > 0)
        {
            return new CheckedBusiness($"Fyll ut {JoinNorwegian(missing)}.");
        }

        if (request.BusinessName.Length > 200 || request.Address.Length > 200)
        {
            return new CheckedBusiness("Navn og adresse kan ha maks 200 tegn.");
        }

        if (!PhoneNumber.IsValid(request.Phone))
        {
            return new CheckedBusiness("Oppgi et gyldig telefonnummer, f.eks. 912 34 567.");
        }

        if (request.PostalCode is not { Length: 4 } || !request.PostalCode.All(char.IsDigit))
        {
            return new CheckedBusiness("Postnummer må være 4 siffer.");
        }

        // Optional: many work from home without a registered business. Without it there is no badge, and the
        // page waits for BESTI's approval like every other (the owner confirms the e-mail and gives a phone)
        var orgNumber = request.OrgNumber?.Replace(" ", "") is { Length: > 0 } typed ? typed : null;
        if (orgNumber is not null && (orgNumber.Length != 9 || !orgNumber.All(char.IsDigit)))
        {
            return new CheckedBusiness("Organisasjonsnummeret må være 9 siffer, eller la feltet stå tomt.");
        }

        if (orgNumber is not null && !OrgNumber.IsValid(orgNumber))
        {
            return new CheckedBusiness("Ugyldig organisasjonsnummer. Sjekk at det er skrevet riktig, eller la feltet stå tomt.");
        }

        if (!Enum.TryParse<BusinessCategory>(request.Category, out var category) || !Enum.IsDefined(category))
        {
            return new CheckedBusiness("Velg en gyldig kategori.");
        }

        if (!request.AcceptDataProcessing)
        {
            return new CheckedBusiness("Du må godta databehandleravtalen for å registrere bedriften.");
        }

        // Only real, active businesses (when the register does not answer, the registration goes on
        // without "Verifisert bedrift"; the weekly check adds it later)
        DateTime? verifiedUtc = null;
        if (registry is not null && orgNumber is not null)
        {
            var lookup = await registry.LookupAsync(orgNumber, cancellationToken);
            if (lookup.Status == RegistryStatus.Active)
            {
                verifiedUtc = DateTime.UtcNow;
            }

            if (lookup.Status == RegistryStatus.NotFound)
            {
                return new CheckedBusiness(
                    "Fant ikke virksomheten i Enhetsregisteret (Brønnøysund). Sjekk organisasjonsnummeret.");
            }

            if (lookup.Status == RegistryStatus.Closed)
            {
                return new CheckedBusiness("Virksomheten er slettet, konkurs eller under avvikling i Enhetsregisteret.");
            }
        }

        // The login e-mail is never shown: with a public one anyone could lock the owner out with wrong passwords
        var contactEmail = string.IsNullOrWhiteSpace(request.ContactEmail)
            ? null
            : request.ContactEmail.Trim().ToLowerInvariant();
        if (contactEmail is not null && (!contactEmail.Contains('@') || contactEmail.Length > 250))
        {
            return new CheckedBusiness("Ugyldig e-post til kunder.");
        }

        return new CheckedBusiness(null, category, verifiedUtc, contactEmail, orgNumber);
    }

    // null = free; otherwise why the org number cannot be used
    private async Task<string?> OrgNumberTakenAsync(string? orgNumber, CancellationToken cancellationToken)
    {
        if (orgNumber is null)
        {
            return null; // no number: the owner's e-mail is the only thing that must be new (checked separately)
        }

        var existing = await dbContext.Businesses.Where(b => b.OrgNumber == orgNumber)
            .Select(b => new { b.Id })
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is null)
        {
            return null;
        }

        // BESTI already set the page up for them: the owner takes it over with the link instead
        var waitsForOwner = !await dbContext.Users.AnyAsync(u => u.BusinessId == existing.Id, cancellationToken);
        return waitsForOwner
            ? "BESTI har allerede satt opp denne bedriften for dere. Se etter e-posten fra BESTI, " +
              "eller skriv til post@bestiapp.no, så sender vi lenken på nytt."
            : "Denne bedriften er allerede registrert.";
    }

    private async Task<Business> NewBusinessAsync(RegisterBusinessRequest request, CheckedBusiness checkedInput,
        CancellationToken cancellationToken)
    {
        // Map position from the address; the business is saved without it when not found
        var location =
            await geocoding.GeocodeAsync(request.Address.Trim(), request.PostalCode.Trim(), cancellationToken);
        return new Business
        {
            Id = Guid.NewGuid(),
            Name = request.BusinessName.Trim(),
            Slug = await BusinessSlugs.NewAsync(dbContext, request.BusinessName, request.City, cancellationToken),
            OrgNumber = checkedInput.OrgNumber,
            Category = checkedInput.Category,
            Email = checkedInput.ContactEmail,
            PhoneNumber = request.Phone.Trim(),
            Address = request.Address.Trim(),
            PostalCode = request.PostalCode.Trim(),
            City = request.City.Trim(),
            Latitude = location?.Latitude,
            Longitude = location?.Longitude,
            IsHidden = true, // customers see it after the owner confirms the email and BESTI approves it
            DataProcessingAcceptedUtc = DateTime.UtcNow,
            CreatedUtc = DateTime.UtcNow,
            VerifiedUtc = checkedInput.VerifiedUtc,
            ReferralSource = ReferralSources.Clean(request.ReferralSource),
            // "Anbefal BESTI": the colleague whose link was used (an unknown code is simply ignored)
            ReferredByBusinessId = await Referrals.FindAsync(dbContext, request.ReferralCode, cancellationToken)
        };
    }

    // Defaults so the business is bookable right away: owner as employee, Mon-Fri 09-17
    private void AddDefaults(Business business)
    {
        dbContext.Employees.Add(new Employee
        {
            Id = Guid.NewGuid(),
            Name = business.Name,
            LastName = "",
            BusinessId = business.Id
        });

        foreach (var day in new[]
                     { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            dbContext.OpeningHours.Add(new OpeningHours
            {
                Id = Guid.NewGuid(),
                DayOfWeek = day,
                OpensAt = new TimeOnly(9, 0),
                ClosesAt = new TimeOnly(17, 0),
                BusinessId = business.Id
            });
        }
    }

    // After the owner has confirmed the email: an approved business becomes visible to customers,
    // a new one waits and BESTI gets a one-click approval link (anyone can type someone else's org number)
    public async Task ShowBusinessOfOwnerAsync(string userId, CancellationToken cancellationToken = default)
    {
        var owner = await userManager.FindByIdAsync(userId);
        if (owner is not { EmailConfirmed: true, BusinessId: not null })
        {
            return;
        }

        var business = await dbContext.Businesses.FindAsync([owner.BusinessId.Value], cancellationToken);
        // Closed by BESTI: a confirmation link opened again must not open the page
        if (business is not { IsHidden: true, SuspendedUtc: null })
        {
            return;
        }

        if (business.ApprovedUtc is not null)
        {
            business.IsHidden = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        // Already waiting for BESTI (the owner clicked the link again): the first approval link stays valid
        if (business.ApprovalTokenHash is not null)
        {
            return;
        }

        var token = SecureToken.New();
        business.ApprovalTokenHash = SecureToken.Hash(token);
        await dbContext.SaveChangesAsync(cancellationToken);
        await TrySendApprovalRequestAsync(business, owner.Email!, token, cancellationToken);
    }

    public async Task<BusinessApprovalDto?> GetApprovalAsync(string token,
        CancellationToken cancellationToken = default)
    {
        var business = await FindByApprovalTokenAsync(token, cancellationToken);
        return business is null
            ? null
            : new BusinessApprovalDto(business.Name, business.OrgNumber, business.Category.ToString(), business.Address,
                business.PostalCode, business.City, await OwnerEmailAsync(business.Id, cancellationToken) ?? "",
                business.PhoneNumber);
    }

    // The business shows up for customers and the owner gets a mail; the link works only once
    public async Task<bool> ApproveAsync(string token, CancellationToken cancellationToken = default)
    {
        var business = await FindByApprovalTokenAsync(token, cancellationToken);
        if (business is null)
        {
            return false;
        }

        await ApproveAsync(business, cancellationToken);
        return true;
    }

    // The same from the admin page: only a business that waits for approval (the owner confirmed the e-mail)
    public async Task<bool> ApproveByIdAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await FindWaitingAsync(businessId, cancellationToken);
        if (business is null)
        {
            return false;
        }

        await ApproveAsync(business, cancellationToken);
        return true;
    }

    public async Task<bool> RejectAsync(string token, CancellationToken cancellationToken = default)
    {
        var business = await FindByApprovalTokenAsync(token, cancellationToken);
        if (business is null)
        {
            return false;
        }

        await RejectAsync(business, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteUnclaimedByIdAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId && !b.IsDemo,
            cancellationToken);
        if (business is null || await dbContext.Users.AnyAsync(u => u.BusinessId == businessId, cancellationToken))
        {
            return false;
        }

        await DeleteBusinessAsync(business, cancellationToken);
        return true;
    }

    public async Task<bool> RejectByIdAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await FindWaitingAsync(businessId, cancellationToken);
        if (business is null)
        {
            return false;
        }

        await RejectAsync(business, cancellationToken);
        return true;
    }

    private async Task ApproveAsync(Business business, CancellationToken cancellationToken)
    {
        business.ApprovedUtc = DateTime.UtcNow;
        business.ApprovalTokenHash = null;
        business.IsHidden = false;
        await RecheckRegistryAsync(business, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        var body =
            "Hei!\n\n" +
            $"{business.Name} er nå godkjent og synlig for kundene på BESTI.\n" +
            $"Logg inn for å legge til tjenester, ansatte og åpningstider:\n{webBaseUrl}/panel\n\n" +
            "Hilsen BESTI";
        try
        {
            var ownerEmail = await OwnerEmailAsync(business.Id, cancellationToken);
            if (ownerEmail is not null)
            {
                await emailService.SendAsync(ownerEmail, "Bedriften din er godkjent hos BESTI", body,
                    cancellationToken);
            }
        }
        catch (Exception)
        {
            // The approval is saved; the owner also sees it in the panel
        }
    }

    // Someone registered an org number that is not theirs: the business and the owner account are
    // deleted, so the real owner can register it, and the person who registered gets a mail
    private async Task RejectAsync(Business business, CancellationToken cancellationToken)
    {
        var ownerEmail = await OwnerEmailAsync(business.Id, cancellationToken);
        var body =
            "Hei!\n\n" +
            $"Registreringen av {business.Name} hos BESTI ble avvist, og kontoen er slettet.\n" +
            "Vi kunne ikke bekrefte at du representerer bedriften.\n\n" +
            "Mener du at dette er feil? Kontakt oss på post@bestiapp.no.\n\n" +
            "Hilsen BESTI";
        await DeleteBusinessAsync(business, cancellationToken);
        try
        {
            if (ownerEmail is not null)
            {
                await emailService.SendAsync(ownerEmail, "Registreringen hos BESTI ble avvist", body,
                    cancellationToken);
            }
        }
        catch (Exception)
        {
            // The registration is deleted anyway
        }
    }

    // "Slett bedrift" in the panel: the owner confirms with the password. Coming visits must be cancelled
    // first in the calendar, so every customer gets the normal cancel e-mail
    public async Task<string?> DeleteOwnBusinessAsync(string userId, string? password,
        CancellationToken cancellationToken = default)
    {
        var owner = await userManager.FindByIdAsync(userId);
        if (owner?.BusinessId is not Guid businessId)
        {
            return "Fant ikke bedriften.";
        }

        if (!await userManager.CheckPasswordAsync(owner, password ?? ""))
        {
            return "Passordet er feil.";
        }

        var now = DateTime.UtcNow;
        if (await dbContext.Bookings.AnyAsync(b => b.Employee.BusinessId == businessId
                                                   && b.Status != BookingStatus.Avlyst && b.StartUtc > now,
                cancellationToken))
        {
            return "Dere har kommende timer. Avlys dem i kalenderen først, så får kundene beskjed.";
        }

        var business = await dbContext.Businesses.FindAsync([businessId], cancellationToken);
        if (business is null)
        {
            return "Fant ikke bedriften.";
        }

        await DeleteBusinessAsync(business, cancellationToken);
        return null;
    }

    // "Verifisert bedrift" from the day of approval: Brønnøysund is asked again (weeks may have passed since
    // sign-up). When the register does not answer, the badge stays as it was and the weekly check tries again
    private async Task RecheckRegistryAsync(Business business, CancellationToken cancellationToken)
    {
        if (registry is null || business.OrgNumber is null)
        {
            return;
        }

        var lookup = await registry.LookupAsync(business.OrgNumber, cancellationToken);
        business.VerifiedUtc = lookup.Status switch
        {
            RegistryStatus.Active => DateTime.UtcNow,
            RegistryStatus.Unavailable => business.VerifiedUtc,
            _ => null
        };
    }

    // The owner's login e-mail (private), where BESTI's mails to the business go
    private Task<string?> OwnerEmailAsync(Guid businessId, CancellationToken cancellationToken) =>
        dbContext.Users.Where(u => u.BusinessId == businessId).Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<Business?> FindWaitingAsync(Guid businessId, CancellationToken cancellationToken) =>
        dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId && b.ApprovalTokenHash != null,
            cancellationToken);

    private async Task<Business?> FindByApprovalTokenAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 100)
        {
            return null;
        }

        var hash = SecureToken.Hash(token);
        return await dbContext.Businesses.FirstOrDefaultAsync(b => b.ApprovalTokenHash == hash, cancellationToken);
    }

    // Massage and spa pages without an org number are the usual cover for sexual services: BESTI looks twice
    private static bool NeedsExtraCheck(Business business) =>
        business.OrgNumber is null && business.Category is BusinessCategory.Massasje or BusinessCategory.Spa;

    // To BESTI: who registered, a link to the business in Brønnøysund and the one-click approval link
    private async Task TrySendApprovalRequestAsync(Business business, string ownerEmail, string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(adminEmail))
        {
            return;
        }

        var body =
            "Ny bedrift venter på godkjenning:\n\n" +
            (NeedsExtraCheck(business)
                ? "OBS: massasje/spa uten org.nr. Sjekk ekstra nøye at det er vanlig massasje eller spa " +
                  "(ikke erotisk massasje eller escort) før du godkjenner. Ring gjerne først.\n\n"
                : "") +
            $"{business.Name} ({(business.OrgNumber is null ? "uten org.nr., sjekk Instagram/nettside og ring gjerne" : $"org.nr. {business.OrgNumber}")})\n" +
            $"{business.Address}, {business.PostalCode} {business.City}\n" +
            $"Innlogging: {ownerEmail}, e-post til kunder: {business.Email ?? "ingen"}, telefon: {business.PhoneNumber}\n" +
            $"Hørte om BESTI: {business.ReferralSource ?? "ikke oppgitt"}\n\n" +
            (business.OrgNumber is null ? "" : $"Brønnøysund: https://virksomhet.brreg.no/nb/oppslag/enheter/{business.OrgNumber}\n") +
            $"Admin: {webBaseUrl}/admin\n\n" +
            $"Godkjenn: {webBaseUrl}/godkjenn?token={token}\n";
        try
        {
            await emailService.SendAsync(adminEmail, $"Ny bedrift venter på godkjenning: {business.Name}", body,
                cancellationToken);
        }
        catch (Exception)
        {
            // Mail server down: the business waits; it can be approved in the database
        }
    }

    // Mails the confirmation link; a mail error must not undo the registration
    private async Task TrySendConfirmationAsync(AppUser user, CancellationToken cancellationToken)
    {
        var code = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = $"{webBaseUrl}/bekreft-epost?id={Uri.EscapeDataString(user.Id)}&kode={Uri.EscapeDataString(code)}";
        var body =
            "Hei!\n\n" +
            // No business name from the form in the mail: it goes to an address nobody has confirmed yet
            "Takk for at du registrerte bedriften din hos BESTI.\n" +
            $"Klikk på lenken for å bekrefte e-postadressen, så kan du logge inn:\n{link}\n\n" +
            "Har du ikke registrert en bedrift, kan du se bort fra denne e-posten.\n\n" +
            "Hilsen BESTI";
        try
        {
            await emailService.SendAsync(user.Email!, "Bekreft e-postadressen til bedriften din hos BESTI", body,
                cancellationToken);
        }
        catch (Exception)
        {
            // Mail server down: the business is saved, the link can be sent again later
        }
    }

    // A hidden business whose owner never confirmed the e-mail, found by org number or by the owner's
    // e-mail, is deleted together with its owner. A confirmed owner is never touched.
    private async Task RemoveUnconfirmedRegistrationsAsync(string? orgNumber, string email,
        CancellationToken cancellationToken)
    {
        var businessIds = orgNumber is null
            ? []
            : await dbContext.Businesses
                // ApprovedUtc: a page BESTI set up waits for its owner and is never removed by a sign-up
                .Where(b => b.IsHidden && b.OrgNumber == orgNumber && b.ApprovedUtc == null)
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);
        if (await userManager.FindByEmailAsync(email) is { EmailConfirmed: false, BusinessId: Guid ownBusinessId })
        {
            businessIds.Add(ownBusinessId);
        }

        foreach (var businessId in businessIds.Distinct())
        {
            var business = await dbContext.Businesses.FindAsync([businessId], cancellationToken);
            if (business is not { IsHidden: true, ApprovedUtc: null }
                || await dbContext.Users.AnyAsync(u => u.BusinessId == businessId && u.EmailConfirmed,
                    cancellationToken))
            {
                continue;
            }

            await DeleteBusinessAsync(business, cancellationToken);
        }
    }

    // Deletes a business with its owner and everything added in the panel (a rejected registration or
    // "Slett bedrift"). Bookings, reviews and time off are removed by hand first, because
    // the database does not delete them on its own (Restrict). All or nothing: never half a business
    private async Task DeleteBusinessAsync(Business business, CancellationToken cancellationToken)
    {
        // The in-memory test database has no transactions
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var bookings = await dbContext.Bookings.Where(b => b.Employee.BusinessId == business.Id)
            .ToListAsync(cancellationToken);
        var bookingIds = bookings.Select(b => b.Id).ToList();
        var imageFiles = await dbContext.BusinessImages.Where(i => i.BusinessId == business.Id)
            .Select(i => i.FileName)
            .ToListAsync(cancellationToken);
        // Photos the customers added to their reviews go with the reviews
        imageFiles.AddRange(await dbContext.Reviews.Where(r => r.BusinessId == business.Id && r.PhotoFileName != null)
            .Select(r => r.PhotoFileName!)
            .ToListAsync(cancellationToken));
        dbContext.ReviewHelpfuls.RemoveRange(await dbContext.ReviewHelpfuls
            .Where(h => h.Review.BusinessId == business.Id).ToListAsync(cancellationToken));
        dbContext.Reviews.RemoveRange(await dbContext.Reviews.Where(r => r.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        dbContext.BookingMessages.RemoveRange(await dbContext.BookingMessages
            .Where(m => bookingIds.Contains(m.BookingId)).ToListAsync(cancellationToken));
        dbContext.Bookings.RemoveRange(bookings);
        // Kurs dates point to an employee (no cascade from there), so they go by hand like the bookings
        dbContext.CourseDates.RemoveRange(await dbContext.CourseDates.Where(c => c.Service.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        dbContext.TimeOffs.RemoveRange(await dbContext.TimeOffs.Where(t => t.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        dbContext.BookingInvites.RemoveRange(await dbContext.BookingInvites.Where(i => i.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        // The business's bell, and the customers' bells about these visits
        dbContext.Notifications.RemoveRange(await dbContext.Notifications
            .Where(n => n.BusinessId == business.Id || (n.BookingId != null && bookingIds.Contains(n.BookingId.Value)))
            .ToListAsync(cancellationToken));
        dbContext.Favorites.RemoveRange(await dbContext.Favorites.Where(f => f.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        dbContext.OfferConsents.RemoveRange(await dbContext.OfferConsents.Where(c => c.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        dbContext.OfferCampaigns.RemoveRange(await dbContext.OfferCampaigns.Where(c => c.BusinessId == business.Id)
            .ToListAsync(cancellationToken));
        dbContext.LoyaltyRedemptions.RemoveRange(await dbContext.LoyaltyRedemptions
            .Where(r => r.BusinessId == business.Id).ToListAsync(cancellationToken));
        dbContext.FriendTips.RemoveRange(await dbContext.FriendTips
            .Where(t => t.BusinessId == business.Id).ToListAsync(cancellationToken));
        dbContext.BookingSeries.RemoveRange(await dbContext.BookingSeries
            .Where(s => s.BusinessId == business.Id).ToListAsync(cancellationToken));
        dbContext.Feedbacks.RemoveRange(await dbContext.Feedbacks
            .Where(f => f.BusinessId == business.Id).ToListAsync(cancellationToken));
        dbContext.ContentReports.RemoveRange(await dbContext.ContentReports
            .Where(r => r.BusinessId == business.Id).ToListAsync(cancellationToken));
        // The owners' phones stop getting push messages
        dbContext.WebPushSubscriptions.RemoveRange(await dbContext.WebPushSubscriptions
            .Where(s => s.BusinessId == business.Id).ToListAsync(cancellationToken));
        // Businesses this one recommended no longer point to it
        foreach (var referred in await dbContext.Businesses.Where(b => b.ReferredByBusinessId == business.Id)
                     .ToListAsync(cancellationToken))
        {
            referred.ReferredByBusinessId = null;
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var owner in await dbContext.Users.Where(u => u.BusinessId == business.Id)
                     .ToListAsync(cancellationToken))
        {
            var deleted = await userManager.DeleteAsync(owner);
            if (!deleted.Succeeded)
            {
                // The transaction is never committed: everything above is undone
                throw new InvalidOperationException($"Could not delete the owner of business {business.Id}");
            }
        }

        dbContext.Businesses.Remove(business);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        // The files only after the database no longer points to them; a file left behind is no reason to fail
        if (imageStorage is null)
        {
            return;
        }

        foreach (var fileName in imageFiles)
        {
            try
            {
                await imageStorage.DeleteAsync(fileName, cancellationToken);
            }
            catch (Exception)
            {
                // The business is deleted anyway
            }
        }
    }
}