using besti2.Application.Bookings;
using besti2.Application.Offers;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Tilbud": the customer's own yes per business (markedsføringsloven § 15) and the "Meld meg av" link
public class OfferConsentTests
{
    // Monday 5 Jan 2099, 10:00 in Oslo
    private static readonly DateTime FutureMondayAt10 = new(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc);
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    private const string Kari = "kari-user-id";

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static CreateBookingRequest Herreklipp(bool offers) => new(
        new Guid("a1111111-0000-0000-0000-000000000002"),
        new Guid("b1111111-0000-0000-0000-000000000001"),
        FutureMondayAt10, "Kari Nordmann", "+4790000000", "kari@test.example", offers);

    // check if ticking the box when booking saves a yes for that business, and an empty box saves nothing
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Booking_WithTheBox_SavesTheYes(bool offers, int expected)
    {
        await using var db = await CreateSeededDbAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await bookings.CreateAsync(Herreklipp(offers), Kari);

        Assert.Equal(CreateBookingOutcome.Created, result.Outcome);
        Assert.Equal(expected, await db.OfferConsents.CountAsync(c => c.UserId == Kari && c.BusinessId == KlippOgStil));
        if (offers)
        {
            Assert.Equal(OfferConsentSources.Booking, (await db.OfferConsents.SingleAsync()).Source);
        }
    }

    // check if saying yes twice keeps one row, and Min BESTI shows it until the customer says no
    [Fact]
    public async Task AddTwiceAndRemove_KeepsOneThenNone()
    {
        await using var db = await CreateSeededDbAsync();
        var offers = new OfferConsentService(db);

        Assert.Null(await offers.AddAsync(Kari, KlippOgStil, OfferConsentSources.MinBesti, DateTime.UtcNow));
        Assert.Null(await offers.AddAsync(Kari, KlippOgStil, OfferConsentSources.MinBesti, DateTime.UtcNow));

        var mine = Assert.Single(await offers.GetMineAsync(Kari));
        Assert.Equal(KlippOgStil, mine.BusinessId);
        Assert.True(await offers.HasAsync(Kari, KlippOgStil));
        Assert.Empty(await offers.GetMineAsync("someone-else"));

        await offers.RemoveAsync(Kari, KlippOgStil);
        Assert.False(await offers.HasAsync(Kari, KlippOgStil));
    }

    // check if an unknown business cannot get a yes
    [Fact]
    public async Task Add_UnknownBusiness_IsRefused()
    {
        await using var db = await CreateSeededDbAsync();

        var error = await new OfferConsentService(db).AddAsync(Kari, Guid.NewGuid(), OfferConsentSources.MinBesti,
            DateTime.UtcNow);

        Assert.Equal("Fant ikke bedriften.", error);
        Assert.False(await db.OfferConsents.AnyAsync());
    }

    // check if the link in an offer shows the business and says no once, without logging in
    [Fact]
    public async Task Unsubscribe_WithTheLink_RemovesOnlyThatYes()
    {
        await using var db = await CreateSeededDbAsync();
        var offers = new OfferConsentService(db);
        await offers.AddAsync(Kari, KlippOgStil, OfferConsentSources.Booking, DateTime.UtcNow);
        await offers.AddAsync("ola-user-id", KlippOgStil, OfferConsentSources.Booking, DateTime.UtcNow);
        var token = (await db.OfferConsents.SingleAsync(c => c.UserId == Kari)).UnsubscribeToken;

        Assert.Equal("Klipp & Stil Frisør", await offers.GetByUnsubscribeTokenAsync(token));
        Assert.True(await offers.UnsubscribeAsync(token));

        Assert.False(await offers.HasAsync(Kari, KlippOgStil));
        Assert.True(await offers.HasAsync("ola-user-id", KlippOgStil));
        Assert.Null(await offers.GetByUnsubscribeTokenAsync(token));
        Assert.False(await offers.UnsubscribeAsync(token));
        Assert.False(await offers.UnsubscribeAsync("short"));
    }
}
