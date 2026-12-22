using besti2.Application.Admin;
using besti2.Application.Businesses;
using besti2.Application.Common;
using besti2.Application.Email;
using besti2.Application.Geocoding;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// webBaseUrl = address of the Next.js site, for the link in the e-mail;
// registry = Brønnøysund (null in tests that do not need it)
public class BusinessSetupService(
    AppDbContext dbContext,
    UserManager<AppUser> userManager,
    IGeocodingService geocoding,
    IEmailService emailService,
    string webBaseUrl,
    IBusinessRegistry? registry = null)
    : IBusinessSetupService
{
    // The owner has two weeks to take the page over (a new link can be sent at any time)
    public const int InviteDays = 14;

    public async Task<AdminSetupResult> CreateAsync(AdminSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.BusinessName)
            || string.IsNullOrWhiteSpace(request.Address)
            || string.IsNullOrWhiteSpace(request.PostalCode)
            || string.IsNullOrWhiteSpace(request.City)
            || request.BusinessName.Length > 200
            || request.Address.Length > 200
            || request.City.Length > 200)
        {
            return Error("Fyll ut alle feltene.");
        }

        // The phone number is optional here (often not in the price list): the owner gives it when taking the page over
        var phone = request.Phone?.Trim() ?? "";
        if (phone != "" && !PhoneNumber.IsValid(phone))
        {
            return Error("Oppgi et gyldig telefonnummer, f.eks. 912 34 567.");
        }

        if (request.PostalCode.Trim() is not { Length: 4 } postalCode || !postalCode.All(char.IsDigit))
        {
            return Error("Postnummer må være 4 siffer.");
        }

        // Optional, like in the sign-up: a page without it gets no "Verifisert bedrift" badge
        var orgNumber = request.OrgNumber?.Replace(" ", "") is { Length: > 0 } typed ? typed : null;
        if (orgNumber is not null
            && (orgNumber.Length != 9 || !orgNumber.All(char.IsDigit) || !OrgNumber.IsValid(orgNumber)))
        {
            return Error("Ugyldig organisasjonsnummer. Sjekk at det er skrevet riktig, eller la feltet stå tomt.");
        }

        if (!Enum.TryParse<BusinessCategory>(request.Category, out var category) || !Enum.IsDefined(category))
        {
            return Error("Velg en gyldig kategori.");
        }

        var contactEmail = string.IsNullOrWhiteSpace(request.ContactEmail)
            ? null
            : request.ContactEmail.Trim().ToLowerInvariant();
        if (contactEmail is not null && (!contactEmail.Contains('@') || contactEmail.Length > 250))
        {
            return Error("Ugyldig e-post til kunder.");
        }

        var (services, priceError) = PriceList.Parse(request.PriceList);
        if (priceError is not null)
        {
            return Error(priceError);
        }

        if (orgNumber is not null && await dbContext.Businesses.AnyAsync(b => b.OrgNumber == orgNumber, cancellationToken))
        {
            return Error("Denne bedriften er allerede registrert.");
        }

        DateTime? verifiedUtc = null;
        if (registry is not null && orgNumber is not null)
        {
            var lookup = await registry.LookupAsync(orgNumber, cancellationToken);
            switch (lookup.Status)
            {
                case RegistryStatus.NotFound:
                    return Error("Fant ikke virksomheten i Enhetsregisteret (Brønnøysund). Sjekk organisasjonsnummeret.");
                case RegistryStatus.Closed:
                    return Error("Virksomheten er slettet, konkurs eller under avvikling i Enhetsregisteret.");
                case RegistryStatus.Active:
                    verifiedUtc = DateTime.UtcNow;
                    break;
            }
        }

        var location = await geocoding.GeocodeAsync(request.Address.Trim(), postalCode, cancellationToken);
        var nowUtc = DateTime.UtcNow;
        var business = new Business
        {
            Id = Guid.NewGuid(),
            Name = request.BusinessName.Trim(),
            Slug = await BusinessSlugs.NewAsync(dbContext, request.BusinessName, request.City, cancellationToken),
            OrgNumber = orgNumber,
            Category = category,
            Email = contactEmail,
            PhoneNumber = phone,
            Address = request.Address.Trim(),
            PostalCode = postalCode,
            City = request.City.Trim(),
            Latitude = location?.Latitude,
            Longitude = location?.Longitude,
            // Hidden until the owner has taken it over: nobody would answer the bookings before that
            IsHidden = true,
            // BESTI made it, so there is nothing left to approve
            ApprovedUtc = nowUtc,
            CreatedUtc = nowUtc,
            PreviewToken = SecureToken.New(),
            VerifiedUtc = verifiedUtc,
            ReferralSource = ReferralSources.Clean(request.ReferralSource),
            ReferredByBusinessId = await Referrals.FindAsync(dbContext, request.ReferralCode, cancellationToken)
        };
        dbContext.Businesses.Add(business);
        // The same defaults as a normal sign-up: the business as the only employee, Mon–Fri 09–17
        dbContext.Employees.Add(new Employee
        {
            Id = Guid.NewGuid(), Name = business.Name, LastName = "", BusinessId = business.Id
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

        foreach (var service in services)
        {
            dbContext.Services.Add(new Service
            {
                Id = Guid.NewGuid(),
                Name = service.Name,
                Description = service.Description,
                DurationMinutes = service.DurationMinutes,
                PriceNok = service.PriceNok,
                PriceType = Enum.Parse<PriceType>(service.PriceType),
                BusinessId = business.Id
            });
        }

        try
        {
            // One SaveChanges: the page is saved with all its services, or not at all
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Error("Denne bedriften er allerede registrert.");
        }

        return new AdminSetupResult(business.Id, null);
    }

    public async Task<string?> InviteOwnerAsync(Guid businessId, string? email, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var address = email?.Trim().ToLowerInvariant() ?? "";
        if (address.Length is < 3 or > 250 || !address.Contains('@') || address.Contains(' '))
        {
            return "Skriv en gyldig e-postadresse.";
        }

        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, cancellationToken);
        if (business is null || business.IsDemo)
        {
            return "Fant ikke bedriften.";
        }

        if (await dbContext.Users.AnyAsync(u => u.BusinessId == businessId, cancellationToken))
        {
            return "Bedriften har allerede en eier.";
        }

        if (business.SuspendedUtc is not null)
        {
            return "Bedriften er stengt av BESTI. Åpne den igjen først.";
        }

        // One account, one role: the owner logs in with a new address that no BESTI account uses yet
        if (await userManager.FindByEmailAsync(address) is not null)
        {
            return "Denne e-posten har allerede en BESTI-konto. Be eieren om en annen e-post til innloggingen.";
        }

        var token = SecureToken.New();
        business.OwnerInviteEmail = address;
        business.OwnerInviteTokenHash = SecureToken.Hash(token);
        business.OwnerInviteExpiresUtc = nowUtc.AddDays(InviteDays);
        await dbContext.SaveChangesAsync(cancellationToken);

        var serviceCount = await dbContext.Services.CountAsync(s => s.BusinessId == businessId && !s.IsDeleted,
            cancellationToken);
        var link = $"{webBaseUrl}/overta-bedrift?kode={Uri.EscapeDataString(token)}";
        var body =
            "Hei!\n\n" +
            $"Nå har vi satt opp {business.Name} på BESTI for dere, med {serviceCount} " +
            $"{(serviceCount == 1 ? "tjeneste" : "tjenester")} og prisene fra prislisten deres. " +
            "Siden er ikke synlig for kunder ennå.\n\n" +
            $"Åpne lenken, se over og velg et passord. Da er siden deres, og kundene kan bestille:\n{link}\n\n" +
            "Etterpå kan dere endre alt i panelet: tjenester, priser, åpningstider, ansatte og bilder.\n\n" +
            $"Lenken virker i {InviteDays} dager. Har dere spørsmål, er det bare å svare på denne e-posten.\n\n" +
            "Hilsen BESTI\nbestiapp.no";
        try
        {
            await emailService.SendAsync(address, $"{business.Name} er klar på BESTI", body, cancellationToken);
        }
        catch (Exception)
        {
            return "Lenken er laget, men e-posten kunne ikke sendes. Prøv igjen om litt.";
        }

        return null;
    }

    public async Task<string?> PreviewTokenAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, cancellationToken);
        if (business is not { IsHidden: true, IsDemo: false, SuspendedUtc: null }
            || await dbContext.Users.AnyAsync(u => u.BusinessId == businessId, cancellationToken))
        {
            return null;
        }

        if (business.PreviewToken is null)
        {
            business.PreviewToken = SecureToken.New();
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return business.PreviewToken;
    }

    public async Task<bool> IsUnclaimedAsync(Guid businessId, CancellationToken cancellationToken = default) =>
        await dbContext.Businesses.AnyAsync(b => b.Id == businessId && b.IsHidden && !b.IsDemo
                                                 && b.SuspendedUtc == null, cancellationToken)
        && !await dbContext.Users.AnyAsync(u => u.BusinessId == businessId, cancellationToken);

    public async Task<string?> SetDescriptionAsync(Guid businessId, string? description,
        CancellationToken cancellationToken = default)
    {
        if (!await IsUnclaimedAsync(businessId, cancellationToken))
        {
            return NotUnclaimed;
        }

        var text = description?.Trim() ?? "";
        if (text.Length > 1000)
        {
            return "Beskrivelsen kan ha maks 1000 tegn.";
        }

        var business = await dbContext.Businesses.FirstAsync(b => b.Id == businessId, cancellationToken);
        business.Description = text == "" ? null : text;
        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    // Same wording everywhere: after the take-over the owner changes the page in the panel
    public const string NotUnclaimed = "Dette går bare for en skjult side uten eier. Eieren endrer siden i panelet.";

    public async Task<OwnerInviteDto?> GetInviteAsync(string token, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var business = await FindInviteAsync(token, nowUtc, cancellationToken);
        if (business is null)
        {
            return null;
        }

        var services = await dbContext.Services.AsNoTracking()
            .Where(s => s.BusinessId == business.Id && !s.IsDeleted)
            .OrderBy(s => s.Name)
            .Select(s => new OwnerInviteServiceDto(s.Name, s.DurationMinutes, s.PriceNok, s.PriceType.ToString()))
            .ToListAsync(cancellationToken);
        return new OwnerInviteDto(business.Name, business.Address, business.PostalCode, business.City,
            business.OwnerInviteEmail!, services, NeedsPhone: string.IsNullOrWhiteSpace(business.PhoneNumber));
    }

    public async Task<string?> TakeOverAsync(string token, TakeOverRequest request, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var business = await FindInviteAsync(token, nowUtc, cancellationToken);
        if (business is null)
        {
            return "Lenken er ugyldig eller utløpt. Skriv til post@bestiapp.no, så sender vi en ny.";
        }

        if (!request.AcceptDataProcessing)
        {
            return "Du må godta vilkårene og databehandleravtalen for å ta over siden.";
        }

        // Set up without a phone number: customers need one to reach the business, so it is asked for here
        var phone = request.Phone?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(business.PhoneNumber) && !PhoneNumber.IsValid(phone))
        {
            return "Oppgi et gyldig telefonnummer, f.eks. 912 34 567.";
        }

        var password = request.Password ?? "";
        foreach (var validator in userManager.PasswordValidators)
        {
            if (!(await validator.ValidateAsync(userManager, new AppUser(), password)).Succeeded)
            {
                return "Passordet må ha minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.";
            }
        }

        var email = business.OwnerInviteEmail!;
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return "E-postadressen er allerede i bruk. Skriv til post@bestiapp.no, så hjelper vi deg.";
        }

        // All or nothing: the account and the page change together (the in-memory test database has no transactions)
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        // The link went to this address, so opening it confirms the e-mail
        var user = new AppUser
        {
            UserName = email, Email = email, EmailConfirmed = true, BusinessId = business.Id, CreatedUtc = nowUtc
        };
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return "Kunne ikke opprette kontoen. Prøv igjen.";
        }

        business.OwnerInviteEmail = null;
        business.OwnerInviteTokenHash = null;
        business.OwnerInviteExpiresUtc = null;
        business.PreviewToken = null;
        if (string.IsNullOrWhiteSpace(business.PhoneNumber))
        {
            business.PhoneNumber = phone;
        }

        business.DataProcessingAcceptedUtc = nowUtc;
        business.IsHidden = business.SuspendedUtc is not null;
        dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            BusinessId = business.Id,
            Text = "Velkommen! Siden er synlig nå. Legg til bilder og sjekk åpningstidene",
            Link = "/panel/galleri",
            CreatedUtc = nowUtc
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return null;
    }

    // Only while nobody owns the page and the link is fresh
    private async Task<Business?> FindInviteAsync(string token, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 100)
        {
            return null;
        }

        var hash = SecureToken.Hash(token);
        var business = await dbContext.Businesses.FirstOrDefaultAsync(
            b => b.OwnerInviteTokenHash == hash && b.OwnerInviteExpiresUtc > nowUtc && !b.IsDemo, cancellationToken);
        return business is null || await dbContext.Users.AnyAsync(u => u.BusinessId == business.Id, cancellationToken)
            ? null
            : business;
    }

    private static AdminSetupResult Error(string message) => new(null, message);
}
