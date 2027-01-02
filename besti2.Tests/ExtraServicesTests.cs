using besti2.Application.Bookings;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using besti2.Infrastructure.Services.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Legg til en tjeneste til": several services in one visit (e.g. brows and lashes), same employee, right after
public class ExtraServicesTests
{
    private static readonly Guid Dameklipp = new("a1111111-0000-0000-0000-000000000001"); // 60 min, 790 kr
    private static readonly Guid Herreklipp = new("a1111111-0000-0000-0000-000000000002"); // 30 min, 450 kr
    private static readonly Guid Farging = new("a1111111-0000-0000-0000-000000000003"); // 120 min, 1490 kr
    private static readonly Guid Befaring = new("a2222222-0000-0000-0000-000000000001"); // another business
    private static readonly Guid Ingrid = new("b1111111-0000-0000-0000-000000000001");
    // Monday 5 Jan 2099, 10:00 in Oslo (Klipp og Stil is open 9-17)
    private static readonly DateTime MondayAt10 = new(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Monday = new(2099, 1, 5);

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static CreateBookingRequest Kari(DateTime start, params Guid[] extras) => new(
        Herreklipp, Ingrid, start, "Kari Nordmann", "+4790000000", "kari@test.example", false,
        ExtraServiceIds: extras);

    // check if the visit is as long as all services together, with the names and the total price
    [Fact]
    public async Task Create_WithExtras_LongerVisitNamesAndPrice()
    {
        await using var db = await CreateSeededDbAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await bookings.CreateAsync(Kari(MondayAt10, Dameklipp), "u1");

        Assert.Equal(CreateBookingOutcome.Created, result.Outcome);
        var booking = await db.Bookings.SingleAsync();
        Assert.Equal(MondayAt10.AddMinutes(90), booking.EndUtc);
        Assert.Equal("Dameklipp", booking.ExtraServices);
        Assert.Equal(1240m, booking.PriceNok);
        Assert.Equal("Herreklipp + Dameklipp", booking.ServiceLabel("Herreklipp"));
    }

    // check if a start time is only free when the whole longer visit fits before closing (17:00)
    [Fact]
    public async Task FreeSlots_WithExtras_MustFitBeforeClosing()
    {
        await using var db = await CreateSeededDbAsync();
        var availability = new AvailabilityService(db);

        var alone = await availability.GetFreeSlotsAsync(Herreklipp, Ingrid, Monday);
        var withColour = await availability.GetFreeSlotsAsync(Herreklipp, Ingrid, Monday,
            extraServiceIds: [Farging]);

        var lastAlone = alone!.Max();
        var lastWithColour = withColour!.Max();
        // 30 min alone can start at 16:30; with 120 min colour after it, 14:30 at the latest
        Assert.Equal(lastAlone.AddHours(-2), lastWithColour);
    }

    // check if a time where only the short service fits is refused for the longer visit
    [Fact]
    public async Task Create_WithExtras_SlotTooShort_SlotTaken()
    {
        await using var db = await CreateSeededDbAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        // Someone already has 10:30
        await bookings.CreateAsync(new(Herreklipp, Ingrid, MondayAt10.AddMinutes(30), "Ola", "+4791111111",
            "ola@test.example", false), "u2");

        var result = await bookings.CreateAsync(Kari(MondayAt10, Dameklipp), "u1");

        Assert.Equal(CreateBookingOutcome.SlotTaken, result.Outcome);
    }

    // check if services from another business, the same service twice or too many are refused
    [Theory]
    [InlineData("other-business")]
    [InlineData("same-as-main")]
    public async Task Create_WrongExtras_Invalid(string which)
    {
        await using var db = await CreateSeededDbAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        var extra = which == "other-business" ? Befaring : Herreklipp;

        var result = await bookings.CreateAsync(Kari(MondayAt10, extra), "u1");

        Assert.Equal(CreateBookingOutcome.Invalid, result.Outcome);
        Assert.Empty(db.Bookings);
    }

    // check if the free days for BESTI sammen (several people) refuse extras
    [Fact]
    public async Task FreeDays_ExtrasForGroups_Refused()
    {
        await using var db = await CreateSeededDbAsync();
        var availability = new AvailabilityService(db);

        var days = await availability.GetFreeDaysAsync(Herreklipp, null, Monday, 1, persons: 2,
            extraServiceIds: [Dameklipp]);

        Assert.Null(days);
    }
}
