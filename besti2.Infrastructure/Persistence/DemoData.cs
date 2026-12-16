using besti2.Application.Images;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Persistence;

// The three demo businesses come from the migrations (HasData), so every new database gets them.
// On bestiapp.no they must not exist: customers would see fake businesses and could book there.
// The one example page that does exist there is the showcase below (IsDemo, no bookings, not in the search).
public static class DemoData
{
    public static readonly Guid[] BusinessIds =
    [
        new("11111111-1111-1111-1111-111111111111"), // Klipp & Stil Frisør
        new("22222222-2222-2222-2222-222222222222"), // Fjord Bygg AS
        new("33333333-3333-3333-3333-333333333333"), // Nordlys Massasje
    ];

    // Safe to run on every start: does nothing once they are gone. Returns how many businesses were removed.
    public static async Task<int> RemoveAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var businesses = await dbContext.Businesses
            .Where(b => BusinessIds.Contains(b.Id))
            .ToListAsync(cancellationToken);
        if (businesses.Count == 0)
        {
            return 0;
        }

        dbContext.OpeningHours.RemoveRange(
            await dbContext.OpeningHours.Where(h => BusinessIds.Contains(h.BusinessId)).ToListAsync(cancellationToken));
        dbContext.BookingInvites.RemoveRange(
            await dbContext.BookingInvites.Where(i => BusinessIds.Contains(i.BusinessId)).ToListAsync(cancellationToken));
        dbContext.Employees.RemoveRange(
            await dbContext.Employees.Where(e => BusinessIds.Contains(e.BusinessId)).ToListAsync(cancellationToken));
        dbContext.Services.RemoveRange(
            await dbContext.Services.Where(s => BusinessIds.Contains(s.BusinessId)).ToListAsync(cancellationToken));
        dbContext.Businesses.RemoveRange(businesses);
        await dbContext.SaveChangesAsync(cancellationToken);
        return businesses.Count;
    }

    // BESTI's own example page for businesses: a hair salon with services, staff, opening hours and free times.
    // Not in the search or the sitemap, and every booking, group invite and waitlist is refused there
    public const string ShowcaseSlug = "besti-demo-studio";

    public const string NoBookingMessage =
        "Dette er BESTIs eksempelside, så her kan du ikke bestille. Vil du ha en slik side selv? Registrer bedriften gratis.";

    public static Task<bool> IsDemoAsync(AppDbContext dbContext, Guid businessId,
        CancellationToken cancellationToken = default) =>
        dbContext.Businesses.AnyAsync(b => b.Id == businessId && b.IsDemo, cancellationToken);

    // Safe to run on every start: creates the example page once and never changes it after that.
    // Returns true when it was created now
    public static async Task<bool> EnsureShowcaseAsync(AppDbContext dbContext, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (await dbContext.Businesses.AnyAsync(b => b.IsDemo || b.Slug == ShowcaseSlug, cancellationToken))
        {
            return false;
        }

        var business = new Business
        {
            Id = Guid.NewGuid(),
            Name = "BESTI Demo Studio",
            Slug = ShowcaseSlug,
            // Not a real org number (the sign-up checks real ones in Brønnøysund, so nobody can take it)
            OrgNumber = "000000000",
            Category = BusinessCategory.Frisor,
            Description = "Dette er BESTIs eksempelside. Slik kan siden til bedriften din se ut: tjenester, priser, " +
                          "ansatte, åpningstider og ledige tider, alt på ett sted. Her kan du ikke bestille.",
            PhoneNumber = "+4700000000",
            Address = "Eksempelgata 1",
            PostalCode = "0150",
            City = "Oslo",
            IsDemo = true,
            ApprovedUtc = nowUtc,
            CreatedUtc = nowUtc,
            AutoConfirm = true,
            FreeCancelHours = 24,
            WeeklyReportOff = true,
            LoyaltyVisits = 10,
            LoyaltyReward = "Gratis vask og føn",
            LoyaltyStartUtc = nowUtc,
        };

        business.Services.AddRange(
        [
            NewService("Dameklipp", "Klipp, vask og styling", 60, 690m),
            NewService("Herreklipp", "Klipp og vask", 30, 450m),
            NewService("Barneklipp", "For barn under 12 år", 30, 350m),
            NewService("Farge og klipp", "Hel farge, klipp og styling", 120, 1490m),
            NewService("Vask og føn", "Vask, føn og enkel styling", 30, 390m),
        ]);

        business.Employees.AddRange(
        [
            new Employee { Id = Guid.NewGuid(), Name = "Sara", LastName = "Berg" },
            new Employee { Id = Guid.NewGuid(), Name = "Jonas", LastName = "Lie" },
            new Employee { Id = Guid.NewGuid(), Name = "Mia", LastName = "Hansen" },
        ]);

        // Monday to Friday 09–17 (Thursday until 19) with a lunch break, Saturday 10–15
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                     DayOfWeek.Friday })
        {
            business.OpeningHours.Add(new OpeningHours
            {
                Id = Guid.NewGuid(),
                DayOfWeek = day,
                OpensAt = new TimeOnly(9, 0),
                ClosesAt = day == DayOfWeek.Thursday ? new TimeOnly(19, 0) : new TimeOnly(17, 0),
                BreakStart = new TimeOnly(12, 0),
                BreakEnd = new TimeOnly(12, 30),
            });
        }

        business.OpeningHours.Add(new OpeningHours
        {
            Id = Guid.NewGuid(), DayOfWeek = DayOfWeek.Saturday, OpensAt = new TimeOnly(10, 0),
            ClosesAt = new TimeOnly(15, 0),
        });

        dbContext.Businesses.Add(business);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    // The logo and gallery photos of the example page, saved like a business's own uploads. Only when the page has
    // none yet, so it also fills an example page that was made before the photos existed. Returns how many were added
    public static async Task<int> EnsureShowcaseImagesAsync(AppDbContext dbContext, IBusinessImageService images,
        CancellationToken cancellationToken = default)
    {
        var showcaseId = await dbContext.Businesses.Where(b => b.IsDemo).Select(b => (Guid?)b.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (showcaseId is not Guid id || await dbContext.BusinessImages.AnyAsync(i => i.BusinessId == id, cancellationToken))
        {
            return 0;
        }

        var assembly = typeof(DemoData).Assembly;
        var added = 0;
        // The first gallery photo is the big cover picture at the top of the page
        foreach (var name in new[] { "logo.png", "galleri-1.jpg", "galleri-2.jpg", "galleri-3.jpg", "galleri-4.jpg",
                     "galleri-5.jpg", "galleri-6.jpg" })
        {
            await using var stream = assembly.GetManifestResourceStream($"DemoImages/{name}");
            if (stream is null)
            {
                continue;
            }

            var error = name == "logo.png"
                ? await images.SetLogoAsync(id, stream, stream.Length, cancellationToken)
                : await images.AddGalleryImageAsync(id, stream, stream.Length, cancellationToken);
            if (error is null)
            {
                added++;
            }
        }

        return added;
    }

    private static Service NewService(string name, string description, int minutes, decimal price) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Description = description,
        DurationMinutes = minutes,
        PriceType = PriceType.FastPris,
        PriceNok = price,
    };
}