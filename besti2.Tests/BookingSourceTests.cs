using besti2.Application.Bookings;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using besti2.Infrastructure.Services.Statistics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Hvor kommer kundene fra?": the source from the shared link is saved on the booking and counted in Statistikk
public class BookingSourceTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    // Monday 5 Jan 2099, 10:00 in Oslo
    private static readonly DateTime FutureMondayAt10 = new(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc);

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static CreateBookingRequest At(int hour, string? source) => new(
        new Guid("a1111111-0000-0000-0000-000000000002"),
        new Guid("b1111111-0000-0000-0000-000000000001"),
        FutureMondayAt10.AddHours(hour), "Kari Nordmann", "+4790000000", "kari@test.example", false,
        Source: source);

    // check if only the known sources are saved (anything else from the address is dropped)
    [Theory]
    [InlineData("qr", "qr")]
    [InlineData(" Instagram ", "instagram")]
    [InlineData("tilbud", "tilbud")]
    [InlineData("<script>", null)]
    [InlineData(null, null)]
    public void Clean_KeepsOnlyKnownSources(string? value, string? expected) =>
        Assert.Equal(expected, BookingSources.Clean(value));

    // check if Statistikk counts the online bookings of the period per source, with unknown last
    [Fact]
    public async Task Stats_CountOnlineBookingsPerSource()
    {
        await using var db = await CreateSeededDbAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        await bookings.CreateAsync(At(0, "qr"), "u1");
        await bookings.CreateAsync(At(1, "qr"), "u2");
        await bookings.CreateAsync(At(2, "instagram"), "u3");
        await bookings.CreateAsync(At(3, null), "u4");
        await bookings.CreateAsync(At(4, "hacker"), "u5");

        Assert.Equal("qr", (await db.Bookings.OrderBy(b => b.StartUtc).FirstAsync()).Source);
        var stats = await new BusinessStatsService(db).GetAsync(KlippOgStil, 30, DateTime.UtcNow.AddMinutes(1));

        Assert.NotNull(stats?.Sources);
        Assert.Equal([("qr", 2), ("instagram", 1), (null, 2)],
            stats.Sources.Select(s => (s.Source, s.Bookings)));
    }
}
