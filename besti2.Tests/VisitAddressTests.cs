using besti2.Application.Bookings;
using besti2.Application.Businesses;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Vi kommer til deg": a service done at the customer's place needs the address when booking
public class VisitAddressTests
{
    // Monday 5 Jan 2099, 10:00 in Oslo
    private static readonly DateTime FutureMondayAt10 = new(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid HerreklippId = new("a1111111-0000-0000-0000-000000000002");
    private static readonly Guid DameklippId = new("a1111111-0000-0000-0000-000000000001");
    private static readonly Guid IngridId = new("b1111111-0000-0000-0000-000000000001");

    private static async Task<AppDbContext> CreateDbWithHomeServiceAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        (await db.Services.FindAsync(HerreklippId))!.AtCustomer = true;
        await db.SaveChangesAsync();
        return db;
    }

    private static CreateBookingRequest Booking(Guid serviceId, string? address) => new(serviceId, IngridId,
        FutureMondayAt10, "Kari Nordmann", "+4790000000", "kari@test.example", false, VisitAddress: address);

    // check if a visit at the customer's place is refused without an address, and nothing is saved
    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("Gt 1")]
    public async Task CreateAsync_AtCustomerWithoutAddress_IsRefused(string? address)
    {
        await using var db = await CreateDbWithHomeServiceAsync();
        var service = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await service.CreateAsync(Booking(HerreklippId, address));

        Assert.Equal(CreateBookingOutcome.Invalid, result.Outcome);
        Assert.Contains("adressen", result.Error);
        Assert.Equal(0, await db.Bookings.CountAsync());
    }

    // check if the address is saved without extra spaces, and the business sees it in the calendar
    [Fact]
    public async Task CreateAsync_AtCustomer_SavesTheAddress()
    {
        await using var db = await CreateDbWithHomeServiceAsync();
        var service = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await service.CreateAsync(Booking(HerreklippId, "  Storgata 12,   3015 Drammen "));

        Assert.Equal(CreateBookingOutcome.Created, result.Outcome);
        Assert.Equal("Storgata 12, 3015 Drammen", (await db.Bookings.SingleAsync()).VisitAddress);
        var panel = await service.GetForBusinessAsync(new Guid("11111111-1111-1111-1111-111111111111"),
            new DateOnly(2099, 1, 5), new DateOnly(2099, 1, 5));
        Assert.Equal("Storgata 12, 3015 Drammen", Assert.Single(panel).VisitAddress);
    }

    // check if an address sent for an ordinary visit in the salon is not kept
    [Fact]
    public async Task CreateAsync_InTheSalon_IgnoresAnAddress()
    {
        await using var db = await CreateDbWithHomeServiceAsync();
        var service = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await service.CreateAsync(Booking(DameklippId, "Storgata 12, 3015 Drammen"));

        Assert.Equal(CreateBookingOutcome.Created, result.Outcome);
        Assert.Null((await db.Bookings.SingleAsync()).VisitAddress);
    }

    // check if the business can turn "Vi kommer til deg" on and off for a service, and the page shows it
    [Fact]
    public async Task UpdateService_SavesAtCustomer()
    {
        await using var db = await CreateDbWithHomeServiceAsync();
        var businesses = new BusinessService(db, new FakeGeocodingService(), new FakeImageStorage());
        var klippOgStil = new Guid("11111111-1111-1111-1111-111111111111");

        Assert.Null(await businesses.UpdateServiceAsync(klippOgStil, DameklippId,
            new CreateServiceRequest("Dameklipp", null, 60, 690m, "FastPris", AtCustomer: true)));

        Assert.True((await db.Services.FindAsync(DameklippId))!.AtCustomer);
    }
}
