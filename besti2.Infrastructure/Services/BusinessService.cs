using System.Linq.Expressions;
using besti2.Application.Bookings;
using besti2.Application.Businesses;
using besti2.Application.Common;
using besti2.Application.Geocoding;
using besti2.Application.Images;
using besti2.Domain.Enums;
using besti2.Domain.Entities;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

public class BusinessService(AppDbContext dbContext, IGeocodingService geocoding, IImageStorage imageStorage)
    : IBusinessService
{
    // The database keeps only the file name; the storage knows the public address
    private string? ToLogoUrl(string? fileName) => fileName is null ? null : imageStorage.GetUrl(fileName);

    public Task<BusinessDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetDetailsAsync(b => b.Id == id, false, cancellationToken);

    public Task<BusinessDetailsDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        BusinessSlug.IsValid(slug)
            ? GetDetailsAsync(b => b.Slug == slug, false, cancellationToken)
            : Task.FromResult<BusinessDetailsDto?>(null);

    public async Task<BusinessDetailsDto?> GetPreviewAsync(string slug, string token,
        CancellationToken cancellationToken = default)
    {
        if (!BusinessSlug.IsValid(slug) || string.IsNullOrWhiteSpace(token) || token.Length > 64)
        {
            return null;
        }

        var owners = dbContext.Users.Where(u => u.BusinessId != null).Select(u => u.BusinessId);
        var business = await GetDetailsAsync(
            b => b.Slug == slug && b.PreviewToken == token && b.IsHidden && !b.IsDemo && b.SuspendedUtc == null
                 && !owners.Contains(b.Id),
            true, cancellationToken);
        // Only what the public page shows
        return business is null ? null : business with { SuspendedReason = null, GoogleReviewUrl = null };
    }

    public Task<BusinessDetailsDto?> GetForPanelAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetDetailsAsync(b => b.Id == id, true, cancellationToken);

    private async Task<BusinessDetailsDto?> GetDetailsAsync(Expression<Func<Business, bool>> match, bool includeHidden,
        CancellationToken cancellationToken)
    {
        var business = await dbContext.Businesses
            // Services, employees, hours and photos as separate small queries instead of one huge joined one
            .AsSplitQuery()
            .AsNoTracking()
            .Where(match)
            .Where(b => includeHidden || !b.IsHidden)
            .Select(b => new BusinessDetailsDto(
                b.Id,
                b.Slug,
                b.Name,
                b.Category.ToString(),
                b.Description,
                b.Email,
                b.PhoneNumber,
                b.Address,
                b.PostalCode,
                b.City,
                b.Services
                    .Where(s => !s.IsDeleted)
                    .OrderBy(s => s.Name)
                    .Select(s => new ServiceDto(
                        s.Id, s.Name, s.Description, s.DurationMinutes, s.PriceNok, s.PriceType.ToString(), s.AtCustomer,
                        s.MaxParticipants, s.Category))
                    .ToList(),
                b.Employees
                    .Where(e => !e.IsDeleted)
                    .OrderBy(e => e.Name)
                    .Select(e => new EmployeeDto(e.Id, e.Name, e.LastName))
                    .ToList(),
                b.OpeningHours
                    .OrderBy(h => h.DayOfWeek)
                    .Select(h => new OpeningHoursDto(h.DayOfWeek, h.OpensAt, h.ClosesAt, h.BreakStart, h.BreakEnd))
                    .ToList(),
                b.Latitude,
                b.Longitude,
                // Logo file name for now; turned into a URL below
                b.Images.Where(i => i.Kind == ImageKind.Logo).Select(i => i.FileName).FirstOrDefault(),
                // File names for now; turned into URLs below
                b.Images.Where(i => i.Kind == ImageKind.Galleri)
                    .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedUtc)
                    .Select(i => new GalleryImageDto(i.Id, i.FileName))
                    .ToList(),
                b.IsHidden,
                b.FreeCancelHours,
                b.Website,
                b.AutoConfirm,
                // "Verifisert bedrift": only an approved business that Brønnøysund still says is active
                b.ApprovedUtc != null ? b.VerifiedUtc : null,
                b.LoyaltyVisits,
                b.LoyaltyReward,
                includeHidden ? b.SuspendedReason : null,
                b.ApprovedUtc ?? b.CreatedUtc,
                b.IsDemo,
                includeHidden ? b.GoogleReviewUrl : null,
                b.PageTheme))
            .FirstOrDefaultAsync(cancellationToken);

        return business is null
            ? null
            : business with
            {
                LogoUrl = ToLogoUrl(business.LogoUrl),
                Gallery = business.Gallery.Select(g => g with { Url = imageStorage.GetUrl(g.Url) }).ToList()
            };
    }

    private const decimal MaxPriceNok = 1_000_000m;

    public async Task<string?> AddServiceAsync(Guid businessId, CreateServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateService(request);
        if (error is not null)
        {
            return error;
        }

        var priceType = Enum.Parse<PriceType>(request.PriceType);

        dbContext.Services.Add(new Service
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DurationMinutes = request.DurationMinutes,
            PriceType = priceType,
            PriceNok = priceType == PriceType.EtterAvtale ? null : request.PriceNok,
            AtCustomer = request.AtCustomer,
            MaxParticipants = request.MaxParticipants,
            Category = CleanCategory(request.Category)
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<IReadOnlyList<ServiceTemplateDto>> GetServiceTemplatesAsync(Guid businessId,
        CancellationToken cancellationToken = default)
    {
        var category = await dbContext.Businesses.Where(b => b.Id == businessId).Select(b => (BusinessCategory?)b.Category)
            .FirstOrDefaultAsync(cancellationToken);
        if (category is null)
        {
            return [];
        }

        // A suggestion disappears once the business has a service with that name
        var names = await dbContext.Services.Where(s => s.BusinessId == businessId && !s.IsDeleted)
            .Select(s => s.Name)
            .ToListAsync(cancellationToken);
        var existing = names.Select(n => n.Trim().ToLowerInvariant()).ToHashSet();
        return ServiceTemplates.For(category.Value)
            .Where(t => !existing.Contains(t.Name.ToLowerInvariant()))
            .ToList();
    }

    public async Task<string?> AddServicesAsync(Guid businessId, IReadOnlyList<CreateServiceRequest> requests,
        CancellationToken cancellationToken = default)
    {
        if (requests.Count == 0)
        {
            return "Velg minst én tjeneste.";
        }

        if (requests.Count > ServiceTemplates.MaxPerRequest)
        {
            return $"Du kan legge til maks {ServiceTemplates.MaxPerRequest} tjenester om gangen.";
        }

        // Every one is checked first, so a wrong price on the last one never leaves half of them saved
        foreach (var request in requests)
        {
            var error = ValidateService(request);
            if (error is not null)
            {
                return $"{request.Name?.Trim()}: {error}";
            }
        }

        foreach (var request in requests)
        {
            var priceType = Enum.Parse<PriceType>(request.PriceType);
            dbContext.Services.Add(new Service
            {
                Id = Guid.NewGuid(),
                BusinessId = businessId,
                Name = request.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                DurationMinutes = request.DurationMinutes,
                PriceType = priceType,
                PriceNok = priceType == PriceType.EtterAvtale ? null : request.PriceNok,
                AtCustomer = request.AtCustomer,
                MaxParticipants = request.MaxParticipants,
                Category = CleanCategory(request.Category)
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<string?> UpdateServiceAsync(Guid businessId, Guid serviceId, CreateServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateService(request);
        if (error is not null)
        {
            return error;
        }

        var service = await dbContext.Services.FirstOrDefaultAsync(
            s => s.Id == serviceId && s.BusinessId == businessId && !s.IsDeleted, cancellationToken);
        if (service is null)
        {
            return "Fant ikke tjenesten.";
        }

        var priceType = Enum.Parse<PriceType>(request.PriceType);
        service.Name = request.Name.Trim();
        service.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        service.DurationMinutes = request.DurationMinutes;
        service.PriceType = priceType;
        service.PriceNok = priceType == PriceType.EtterAvtale ? null : request.PriceNok;
        service.AtCustomer = request.AtCustomer;

        // Back to a normal service: coming course dates would be left without a booking page
        if (request.MaxParticipants <= 1 && service.MaxParticipants > 1)
        {
            var nowUtc = DateTime.UtcNow;
            if (await dbContext.CourseDates.AnyAsync(c => c.ServiceId == serviceId && c.EndUtc > nowUtc,
                    cancellationToken))
            {
                return "Slett de kommende kursdatoene først, så kan tjenesten bli en vanlig time.";
            }
        }

        service.MaxParticipants = request.MaxParticipants;
        service.Category = CleanCategory(request.Category);

        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<bool> DeleteServiceAsync(Guid businessId, Guid serviceId,
        CancellationToken cancellationToken = default)
    {
        var service = await dbContext.Services.FirstOrDefaultAsync(
            s => s.Id == serviceId && s.BusinessId == businessId && !s.IsDeleted, cancellationToken);
        if (service is null)
        {
            return false;
        }

        service.IsDeleted = true;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<string?> AddEmployeeAsync(Guid businessId, EmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateEmployee(request);

        if (error is not null)
        {
            return error;
        }

        dbContext.Employees.Add(new Employee
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Name = request.Name.Trim(),
            LastName = request.LastName?.Trim() ?? ""
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<string?> UpdateEmployeeAsync(Guid businessId, Guid employeeId, EmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var error = ValidateEmployee(request);

        if (error is not null)
        {
            return error;
        }

        var employee = await dbContext.Employees.FirstOrDefaultAsync(
            e => e.Id == employeeId && e.BusinessId == businessId && !e.IsDeleted, cancellationToken);

        if (employee is null)
        {
            return "Fant ikke den ansatte.";
        }

        employee.Name = request.Name.Trim();

        employee.LastName = request.LastName?.Trim() ?? "";

        await dbContext.SaveChangesAsync(cancellationToken);

        return null;
    }

    public async Task<string?> DeleteEmployeeAsync(Guid businessId, Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        var employee = await dbContext.Employees.FirstOrDefaultAsync(
            e => e.Id == employeeId && e.BusinessId == businessId && !e.IsDeleted, cancellationToken);
        if (employee is null)
        {
            return "Fant ikke den ansatte.";
        }

        // Without employees nobody can book, so the last one must stay
        var activeCount = await dbContext.Employees
            .CountAsync(e => e.BusinessId == businessId && !e.IsDeleted, cancellationToken);
        if (activeCount <= 1)
        {
            return "Bedriften må ha minst én ansatt.";
        }

        // Visits still ahead would disappear from the calendar with the employee: move them first
        var now = DateTime.UtcNow;
        var upcoming = await dbContext.Bookings
            .CountAsync(b => b.EmployeeId == employeeId && b.StartUtc > now
                             && b.Status != BookingStatus.Avlyst && b.Status != BookingStatus.MotteIkke,
                cancellationToken);
        if (upcoming > 0)
        {
            return upcoming == 1
                ? $"{employee.Name} har 1 kommende time. Flytt eller avlys den først."
                : $"{employee.Name} har {upcoming} kommende timer. Flytt eller avlys dem først.";
        }

        employee.IsDeleted = true;
        // The employee's own login ("/ansatt") ends too
        employee.StaffUserId = null;
        employee.StaffEmail = null;
        employee.StaffInviteTokenHash = null;
        employee.StaffInviteExpiresUtc = null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<string?> FindRedirectSlugAsync(string oldSlug, CancellationToken cancellationToken = default) =>
        await dbContext.BusinessSlugRedirects.AsNoTracking()
            .Where(r => r.OldSlug == oldSlug)
            .Select(r => r.Business.Slug)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<string?> ChangeSlugAsync(Guid businessId, string? slug,
        CancellationToken cancellationToken = default)
    {
        var value = (slug ?? "").Trim().ToLowerInvariant();
        if (!BusinessSlug.IsValid(value))
        {
            return "Bruk bare små bokstaver a-z, tall og bindestrek, for eksempel stenseth-studio.";
        }

        if (BusinessSlug.IsReserved(value))
        {
            return "Denne adressen brukes av BESTI selv. Velg en annen.";
        }

        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, cancellationToken);
        if (business is null)
        {
            return "Fant ikke bedriften.";
        }

        if (business.Slug == value)
        {
            return null;
        }

        if (await dbContext.Businesses.AnyAsync(b => b.Slug == value, cancellationToken))
        {
            return "En annen bedrift har allerede denne adressen.";
        }

        var oldOne = await dbContext.BusinessSlugRedirects.FirstOrDefaultAsync(r => r.OldSlug == value, cancellationToken);
        if (oldOne is not null && oldOne.BusinessId != businessId)
        {
            return "Denne adressen har tilhørt en annen bedrift og sender fortsatt dit. Velg en annen.";
        }

        // Back to an address the firm had before: it is the page again, not a redirect
        if (oldOne is not null)
        {
            dbContext.BusinessSlugRedirects.Remove(oldOne);
        }

        dbContext.BusinessSlugRedirects.Add(new BusinessSlugRedirect
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            OldSlug = business.Slug,
            CreatedUtc = DateTime.UtcNow
        });
        business.Slug = value;
        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<bool> SetPageThemeAsync(Guid businessId, string? theme,
        CancellationToken cancellationToken = default)
    {
        var value = string.IsNullOrWhiteSpace(theme) || theme == "Classic" ? null : theme.Trim();
        if (value is not null && !Business.PageThemes.Contains(value))
        {
            return false;
        }

        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, cancellationToken);
        if (business is null)
        {
            return false;
        }

        business.PageTheme = value;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<string?> UpdateProfileAsync(Guid businessId, UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Phone)
            || string.IsNullOrWhiteSpace(request.Address)
            || string.IsNullOrWhiteSpace(request.City)
            || request.Address.Length > 200 || request.City.Length > 200)
        {
            return "Fyll ut telefon, adresse og by.";
        }

        if (!PhoneNumber.IsValid(request.Phone))
        {
            return "Oppgi et gyldig telefonnummer, f.eks. 912 34 567.";
        }

        if (request.PostalCode is not { Length: 4 } || !request.PostalCode.All(char.IsDigit))
        {
            return "Postnummer må være 4 siffer.";
        }

        if (request.Description is { Length: > 1000 })
        {
            return "Beskrivelsen kan ha maks 1000 tegn.";
        }

        if (!Business.FreeCancelOptions.Contains(request.FreeCancelHours))
        {
            return "Velg en gyldig frist for gratis avbestilling.";
        }

        var contactEmail = string.IsNullOrWhiteSpace(request.ContactEmail)
            ? null
            : request.ContactEmail.Trim().ToLowerInvariant();
        if (contactEmail is not null && (!contactEmail.Contains('@') || contactEmail.Length > 250))
        {
            return "Ugyldig e-post til kunder.";
        }

        var website = ToWebsite(request.Website);
        if (website is { Length: 0 })
        {
            return "Ugyldig nettside. Skriv den f.eks. slik: klippogstil.no";
        }

        var googleReviewUrl = GoogleReviewLink.Clean(request.GoogleReviewUrl);
        if (googleReviewUrl is { Length: 0 })
        {
            return "Lim inn lenken fra Google, f.eks. https://g.page/r/... eller https://search.google.com/local/writereview?placeid=...";
        }

        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, cancellationToken);
        if (business is null)
        {
            return "Fant ikke bedriften.";
        }

        // The login e-mail must stay private (a public one lets anyone lock the owner out)
        var normalizedContact = contactEmail?.ToUpperInvariant();
        if (normalizedContact is not null && await dbContext.Users.AnyAsync(
                u => u.BusinessId == businessId && u.NormalizedEmail == normalizedContact, cancellationToken))
        {
            return "Bruk en annen e-post til kunder enn den du logger inn med, eller la feltet stå tomt.";
        }

        var addressChanged = business.Address != request.Address.Trim() || business.PostalCode != request.PostalCode;
        business.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        business.PhoneNumber = request.Phone.Trim();
        business.Address = request.Address.Trim();
        business.PostalCode = request.PostalCode;
        business.City = request.City.Trim();
        business.Email = contactEmail;
        business.FreeCancelHours = request.FreeCancelHours;
        business.Website = website;
        business.GoogleReviewUrl = googleReviewUrl;
        business.AutoConfirm = request.AutoConfirm;
        // New address, or still no map: look up the map position again (null = no map)
        if (addressChanged || business.Latitude is null)
        {
            var point = await geocoding.GeocodeAsync(business.Address, business.PostalCode, cancellationToken);
            business.Latitude = point?.Latitude;
            business.Longitude = point?.Longitude;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<int> FillMissingLocationsAsync(CancellationToken cancellationToken = default)
    {
        // A few at a time, so a long Geonorge outage is not hammered every hour
        var businesses = await dbContext.Businesses
            .Where(b => b.Latitude == null)
            .OrderBy(b => b.CreatedUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
        var found = 0;
        foreach (var business in businesses)
        {
            var point = await geocoding.GeocodeAsync(business.Address, business.PostalCode, cancellationToken);
            if (point is null)
            {
                continue;
            }

            business.Latitude = point.Value.Latitude;
            business.Longitude = point.Value.Longitude;
            found++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return found;
    }

    public async Task<string?> UpdateOpeningHoursAsync(Guid businessId, UpdateOpeningHoursRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Days is null)
        {
            return "Ugyldige dager.";
        }

        if (request.Days.Any(d => !Enum.IsDefined(d.DayOfWeek))
            || request.Days.Select(d => d.DayOfWeek).Distinct().Count() != request.Days.Count)
        {
            return "Ugyldige dager.";
        }

        if (request.Days.Any(d => d.ClosesAt <= d.OpensAt))
        {
            return "Stengetid må være etter åpningstid.";
        }

        // A break: both times or none, inside the opening hours
        if (request.Days.Any(d => (d.BreakStart is null) != (d.BreakEnd is null)))
        {
            return "Fyll ut både start og slutt på pausen, eller ingen av dem.";
        }

        if (request.Days.Any(d => d.BreakStart is TimeOnly start && d.BreakEnd is TimeOnly end
                                  && (end <= start || start <= d.OpensAt || end >= d.ClosesAt)))
        {
            return "Pausen må være innenfor åpningstiden, og slutt må være etter start.";
        }

        var existing = await dbContext.OpeningHours
            .Where(h => h.BusinessId == businessId)
            .ToListAsync(cancellationToken);

        // Days not in the request become closed
        dbContext.OpeningHours.RemoveRange(
            existing.Where(h => request.Days.All(d => d.DayOfWeek != h.DayOfWeek)));

        foreach (var day in request.Days)
        {
            var row = existing.FirstOrDefault(h => h.DayOfWeek == day.DayOfWeek);
            if (row is null)
            {
                row = new OpeningHours { Id = Guid.NewGuid(), BusinessId = businessId, DayOfWeek = day.DayOfWeek };
                dbContext.OpeningHours.Add(row);
            }

            row.OpensAt = day.OpensAt;
            row.ClosesAt = day.ClosesAt;
            row.BreakStart = day.BreakStart;
            row.BreakEnd = day.BreakEnd;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    // Shared validation for adding and editing a service; returns null when valid
    // "  vipper " -> "Vipper": the same heading even when typed a little differently
    private static string? CleanCategory(string? category)
    {
        var trimmed = string.Join(' ', (category ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return trimmed.Length == 0 ? null : char.ToUpper(trimmed[0]) + trimmed[1..];
    }

    private static string? ValidateService(CreateServiceRequest request)
    {
        if (request.Category?.Trim().Length > 60)
        {
            return "Kategorien kan ha maks 60 tegn.";
        }

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200)
        {
            return "Fyll ut navn på tjenesten (maks 200 tegn).";
        }

        if (request.MaxParticipants < 1 || request.MaxParticipants > BookingRules.MaxParticipants)
        {
            return $"Maks deltakere må være mellom 1 og {BookingRules.MaxParticipants}.";
        }

        // One address per visit, but a kurs has many customers at the same time
        if (request.MaxParticipants > 1 && request.AtCustomer)
        {
            return "Et kurs kan ikke være «Vi kommer til deg».";
        }

        if (request.DurationMinutes < 5 || request.DurationMinutes > 480)
        {
            return "Varighet må være mellom 5 og 480 minutter.";
        }

        // The booking times go in steps of 5 minutes (the field checks it too, but only in the browser)
        if (request.DurationMinutes % 5 != 0)
        {
            return "Varighet må gå opp i 5 minutter (f.eks. 30, 45 eller 60).";
        }

        if (!Enum.TryParse<PriceType>(request.PriceType, out var priceType) || !Enum.IsDefined(priceType))
        {
            return "Velg en gyldig pristype.";
        }

        // "Fast pris" without a price would show "Pris etter avtale" to the customer
        if (priceType == PriceType.FastPris && request.PriceNok is null)
        {
            return "Skriv inn prisen, eller velg «Etter avtale».";
        }

        if (request.PriceNok is < 0)
        {
            return "Prisen kan ikke være negativ.";
        }

        // The database column holds at most 99 999 999,99; no real service costs a million
        if (request.PriceNok is > MaxPriceNok)
        {
            return "Prisen kan være maks 1 000 000 kr.";
        }

        return null;
    }

    // null = no website; "" = not a valid address. Only http and https (never javascript: and the like)
    private static string? ToWebsite(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var text = input.Trim();
        if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            text = "https://" + text;
        }

        return text.Length <= 200
               && Uri.TryCreate(text, UriKind.Absolute, out var uri)
               && uri.Scheme is "http" or "https"
               && uri.Host.Contains('.')
            ? text
            : "";
    }

    // Shared validation for adding and editing an employee; returns null when valid
    private static string? ValidateEmployee(EmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200)
        {
            return "Fyll ut navn på den ansatte (maks 200 tegn).";
        }

        if (request.LastName is { Length: > 200 })
        {
            return "Etternavnet kan være maks 200 tegn.";
        }

        return null;
    }
}