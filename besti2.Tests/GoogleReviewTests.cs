using besti2.Application.Businesses;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

public class GoogleReviewTests
{
    private static readonly DateTime Now = new(2030, 1, 7, 15, 0, 0, DateTimeKind.Utc);

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static Booking Visit(DateTime endUtc, BookingStatus status = BookingStatus.Bekreftet,
        string? userId = "kunde-1") => new()
    {
        Id = Guid.NewGuid(),
        StartUtc = endUtc.AddMinutes(-30),
        EndUtc = endUtc,
        CreatedUtc = Now.AddDays(-5),
        CustomerName = "Ola",
        CustomerPhone = "+4790000000",
        CustomerEmail = "kunde@test.example",
        CustomerUserId = userId,
        Status = status,
        ServiceId = new Guid("a1111111-0000-0000-0000-000000000002"),
        EmployeeId = new Guid("b1111111-0000-0000-0000-000000000001")
    };

    // check if only real Google review and map links are accepted, and always saved as https
    [Theory]
    [InlineData("https://g.page/r/CabcDEF123/review", "https://g.page/r/CabcDEF123/review")]
    [InlineData("g.page/r/CabcDEF123/review", "https://g.page/r/CabcDEF123/review")]
    [InlineData("https://search.google.com/local/writereview?placeid=ChIJ123", "https://search.google.com/local/writereview?placeid=ChIJ123")]
    [InlineData("http://www.google.com/maps/place/Klipp", "https://www.google.com/maps/place/Klipp")]
    [InlineData("https://www.google.no/maps/place/Klipp#x", "https://www.google.no/maps/place/Klipp")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("https://evil.example/g.page", "")]
    [InlineData("https://g.page.evil.example/r/x", "")]
    [InlineData("https://www.google.com/search?q=klipp", "")]
    [InlineData("https://search.google.com/other", "")]
    [InlineData("javascript:alert(1)", "")]
    public void Clean_OnlyGoogleLinks(string input, string? expected)
    {
        Assert.Equal(expected, GoogleReviewLink.Clean(input));
    }

    // check if the bell asks once, a few hours after a confirmed visit, and not for no-shows, old or reviewed visits
    [Fact]
    public async Task ReviewAsk_OnceAfterVisit()
    {
        await using var db = await CreateSeededDbAsync();
        var done = Visit(Now.AddHours(-4));
        var tooSoon = Visit(Now.AddHours(-1));
        var tooOld = Visit(Now.AddDays(-3));
        var noShow = Visit(Now.AddHours(-5), BookingStatus.MotteIkke);
        var walkIn = Visit(Now.AddHours(-5), userId: null);
        var reviewed = Visit(Now.AddHours(-6));
        db.Bookings.AddRange(done, tooSoon, tooOld, noShow, walkIn, reviewed);
        db.Reviews.Add(new Review { Id = Guid.NewGuid(), BookingId = reviewed.Id, BusinessId = new Guid("11111111-1111-1111-1111-111111111111"), CustomerUserId = "kunde-1", CustomerName = "Ola", Stars = 5, CreatedUtc = Now });
        await db.SaveChangesAsync();
        var reminder = new BookingReminder(db, new FakeEmailService(), NullLogger<BookingReminder>.Instance);

        Assert.Equal(1, await reminder.SendReviewAsksAsync(Now));
        Assert.Equal(0, await reminder.SendReviewAsksAsync(Now.AddMinutes(15)));

        var notice = Assert.Single(db.Notifications);
        Assert.Equal(done.Id, notice.BookingId);
        Assert.Equal("Hvordan var timen hos Klipp & Stil Frisør? Gi gjerne en vurdering", notice.Text);
        Assert.Equal($"/min-besti/vurderinger#v-{done.Id}", notice.Link);
    }
}
