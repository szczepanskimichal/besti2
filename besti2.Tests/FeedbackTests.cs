using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

public class FeedbackTests
{
    private static readonly Guid Klipp = new("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime Now = new(2030, 1, 7, 9, 0, 0, DateTimeKind.Utc);

    // check if feedback is saved, e-mailed to BESTI's inbox, listed in admin and can be marked as handled
    [Fact]
    public async Task Send_SavesAndMails()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var email = new FakeEmailService();
        var service = new FeedbackService(db, email, NullLogger<FeedbackService>.Instance, "post@test.example");

        Assert.Equal("Skriv hva du vil si til oss.",
            await service.SendAsync(Klipp, "eier@test.example", "  ", null, null, 0, Now));
        Assert.Null(await service.SendAsync(Klipp, "eier@test.example", "Savner eksport til Excel", "/panel/liste",
            null, 0, Now));

        var mail = Assert.Single(email.Sent);
        Assert.Equal("post@test.example", mail.To);
        Assert.Contains("Savner eksport til Excel", mail.Body);
        Assert.Contains("/panel/liste", mail.Body);
        var item = Assert.Single(await service.GetForAdminAsync());
        Assert.Equal("Klipp & Stil Frisør", item.BusinessName);
        Assert.False(item.HasScreenshot);
        Assert.True(await service.SetHandledAsync(item.Id, true, Now));
        Assert.NotNull((await service.GetForAdminAsync())[0].HandledUtc);
    }

    // check if a business cannot fill the inbox: at most 10 a day
    [Fact]
    public async Task Send_MaxTenADay()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var service = new FeedbackService(db, new FakeEmailService(), NullLogger<FeedbackService>.Instance);
        for (var i = 0; i < 10; i++)
        {
            Assert.Null(await service.SendAsync(Klipp, "eier@test.example", $"Hei {i}", null, null, 0, Now));
        }

        Assert.NotNull(await service.SendAsync(Klipp, "eier@test.example", "En til", null, null, 0, Now));
    }
}
