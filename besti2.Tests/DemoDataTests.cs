using besti2.Application.Bookings;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

public class DemoDataTests
{
    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    // check if the demo businesses with their services, employees and opening hours are removed, and a real one stays
    [Fact]
    public async Task RemoveAsync_RemovesDemoBusinessesOnly()
    {
        await using var db = await CreateSeededDbAsync();
        var real = new Business
        {
            Id = Guid.NewGuid(), Name = "Ekte Frisør", Slug = "ekte-frisor-oslo", OrgNumber = "912345688", Category = BusinessCategory.Frisor,
            Email = "post@ekte.example", PhoneNumber = "+4791234567", Address = "Gata 1", PostalCode = "0150",
            City = "Oslo"
        };
        db.Businesses.Add(real);
        db.Employees.Add(new Employee { Id = Guid.NewGuid(), Name = "Ola", LastName = "Hansen", BusinessId = real.Id });
        await db.SaveChangesAsync();

        var removed = await DemoData.RemoveAsync(db);

        Assert.Equal(3, removed);
        Assert.Equal(real.Id, Assert.Single(await db.Businesses.ToListAsync()).Id);
        Assert.Single(await db.Employees.ToListAsync());
        Assert.Empty(await db.Services.ToListAsync());
        Assert.Empty(await db.OpeningHours.ToListAsync());
    }

    // check if a second start does nothing
    [Fact]
    public async Task RemoveAsync_SecondTime_DoesNothing()
    {
        await using var db = await CreateSeededDbAsync();
        await DemoData.RemoveAsync(db);

        Assert.Equal(0, await DemoData.RemoveAsync(db));
    }

    // check if the ten example pages are created once, with services, staff and opening hours, and never again
    [Fact]
    public async Task EnsureShowcaseAsync_CreatesOnce()
    {
        await using var db = await CreateSeededDbAsync();

        Assert.Equal(12, await DemoData.EnsureShowcaseAsync(db, DateTime.UtcNow));
        Assert.Equal(0, await DemoData.EnsureShowcaseAsync(db, DateTime.UtcNow));

        Assert.Equal(12, await db.Businesses.CountAsync(b => b.IsDemo));
        Assert.Equal(12, await db.Businesses.Where(b => b.IsDemo).Select(b => b.OrgNumber).Distinct().CountAsync());
        var showcase = await db.Businesses.SingleAsync(b => b.Slug == DemoData.ShowcaseSlug);
        Assert.Equal(DemoData.ShowcaseSlug, showcase.Slug);
        Assert.False(showcase.IsHidden);
        Assert.Equal(5, await db.Services.CountAsync(s => s.BusinessId == showcase.Id));
        Assert.Equal(3, await db.Employees.CountAsync(e => e.BusinessId == showcase.Id));
        Assert.Equal(6, await db.OpeningHours.CountAsync(h => h.BusinessId == showcase.Id));
        var cleaning = await db.Businesses.SingleAsync(b => b.Slug == "besti-demo-renhold");
        Assert.Equal(BusinessCategory.Rengjoring, cleaning.Category);
        Assert.Null(cleaning.LoyaltyStartUtc);
        Assert.Contains(await db.Services.Where(s => s.BusinessId == cleaning.Id).ToListAsync(),
            s => s.PriceType == PriceType.PerTime);
    }

    // check if a server that already has the salon example page (made before the other kinds existed) gets the
    // nine new ones, and the salon page stays as it is
    [Fact]
    public async Task EnsureShowcaseAsync_AddsTheNewKindsNextToAnOldSalonPage()
    {
        await using var db = await CreateSeededDbAsync();
        await DemoData.EnsureShowcaseAsync(db, DateTime.UtcNow);
        db.Businesses.RemoveRange(db.Businesses.Where(b => b.IsDemo && b.Slug != DemoData.ShowcaseSlug));
        await db.SaveChangesAsync();
        var salonId = (await db.Businesses.SingleAsync(b => b.IsDemo)).Id;

        Assert.Equal(11, await DemoData.EnsureShowcaseAsync(db, DateTime.UtcNow));

        Assert.Equal(salonId, (await db.Businesses.SingleAsync(b => b.Slug == DemoData.ShowcaseSlug)).Id);
        Assert.Equal(12, await db.Businesses.CountAsync(b => b.IsDemo));
    }

    // check if every example page gets its logo and photos once (they are built into the program)
    [Fact]
    public async Task EnsureShowcaseImagesAsync_AddsLogoAndPhotosOnce()
    {
        await using var db = await CreateSeededDbAsync();
        await DemoData.EnsureShowcaseAsync(db, DateTime.UtcNow);
        var images = new BusinessImageService(db, new FakeImageStorage());

        // a logo and six photos for each of the twelve pages
        Assert.Equal(84, await DemoData.EnsureShowcaseImagesAsync(db, images));
        Assert.Equal(0, await DemoData.EnsureShowcaseImagesAsync(db, images));

        Assert.Equal(12, await db.BusinessImages.CountAsync(i => i.Kind == ImageKind.Logo));
        var showcase = await db.Businesses.SingleAsync(b => b.Slug == DemoData.ShowcaseSlug);
        Assert.Equal(6, await db.BusinessImages.CountAsync(i => i.BusinessId == showcase.Id && i.Kind == ImageKind.Galleri));
        Assert.Equal(1, await db.BusinessImages.CountAsync(i => i.BusinessId == showcase.Id && i.Kind == ImageKind.Logo));
    }

    // check if the example page is left out of the search and the city list
    [Fact]
    public async Task Search_LeavesOutTheShowcase()
    {
        await using var db = await CreateSeededDbAsync();
        await DemoData.RemoveAsync(db);
        await DemoData.EnsureShowcaseAsync(db, DateTime.UtcNow);
        var search = new BusinessSearchService(db, new FakeImageStorage());

        Assert.Empty(await search.GetAllAsync());
        Assert.Empty(await search.GetCitiesAsync());
    }

    // check if nobody can book at the example page
    [Fact]
    public async Task CreateBooking_AtTheShowcase_IsRefused()
    {
        await using var db = await CreateSeededDbAsync();
        var klippOgStil = await db.Businesses.FindAsync(DemoData.BusinessIds[0]);
        klippOgStil!.IsDemo = true;
        await db.SaveChangesAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await bookings.CreateAsync(new CreateBookingRequest(
            new Guid("a1111111-0000-0000-0000-000000000002"), new Guid("b1111111-0000-0000-0000-000000000001"),
            new DateTime(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc), "Kari Nordmann", "+4790000000", "kari@test.example",
            false));

        Assert.Equal(CreateBookingOutcome.Invalid, result.Outcome);
        Assert.Equal(DemoData.NoBookingMessage, result.Error);
        Assert.Empty(await db.Bookings.ToListAsync());
    }

    // check if the example pages get their courses with coming dates once, and only new dates are added later
    [Fact]
    public async Task EnsureCoursesAsync_AddsCoursesWithComingDates()
    {
        await using var db = await CreateSeededDbAsync();
        var now = DateTime.UtcNow;
        await DemoData.EnsureShowcaseAsync(db, now);

        var added = await DemoData.EnsureCoursesAsync(db, now);
        var again = await DemoData.EnsureCoursesAsync(db, now);

        Assert.True(added > 0);
        Assert.Equal(0, again);
        var courses = await db.Services.Where(s => s.MaxParticipants > 1).ToListAsync();
        Assert.Equal(7, courses.Count);
        Assert.All(courses, c => Assert.Contains(db.CourseDates, d => d.ServiceId == c.Id));
        Assert.All(db.CourseDates, d => Assert.True(d.StartUtc > now));
        Assert.DoesNotContain(db.CourseDates, d => d.StartUtc.Month == 12 && d.StartUtc.Day >= 24);
        var puppies = await db.Services.SingleAsync(s => s.Name == "Valpekurs (helg)");
        Assert.All(db.CourseDates.Where(d => d.ServiceId == puppies.Id), d => Assert.Equal(2, d.Days));
        // A month later the dates go further ahead
        Assert.True(await DemoData.EnsureCoursesAsync(db, now.AddDays(30)) > 0);
    }
}
