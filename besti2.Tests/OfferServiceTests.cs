using besti2.Application.Offers;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

// "Tilbud" in the panel: only to customers who said yes, at most two a month, always with "Meld meg av"
public class OfferServiceTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    // Tuesday 15 Dec 2099, 12:00 in Oslo
    private static readonly DateTime Now = new(2099, 12, 15, 11, 0, 0, DateTimeKind.Utc);

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    // Two customers with a yes to Klipp & Stil, one customer without
    private static async Task AddCustomersAsync(AppDbContext db)
    {
        foreach (var (id, email) in new[] { ("u1", "kari@test.example"), ("u2", "ola@test.example"), ("u3", "nei@test.example") })
        {
            db.Users.Add(new AppUser { Id = id, UserName = email, Email = email });
        }

        await db.SaveChangesAsync();
        var consents = new OfferConsentService(db);
        await consents.AddAsync("u1", KlippOgStil, OfferConsentSources.Booking, Now);
        await consents.AddAsync("u2", KlippOgStil, OfferConsentSources.Booking, Now);
    }

    private static SendOfferRequest Offer() =>
        new("20 % på farge torsdag", "Ring eller bestill på nett, gjelder all farge.", new DateOnly(2099, 12, 31));

    // check if only the customers who said yes get it, each with their own "Meld meg av" link and the address
    [Fact]
    public async Task Send_GoesOnlyToCustomersWhoSaidYes()
    {
        await using var db = await CreateSeededDbAsync();
        await AddCustomersAsync(db);
        var mail = new FakeEmailService();
        var offers = new OfferService(db, mail);

        var result = await offers.SendAsync(KlippOgStil, Offer(), Now);

        Assert.Equal(2, result.Sent);
        Assert.Equal(["kari@test.example", "ola@test.example"], mail.Sent.Select(m => m.To).Order());
        var karisToken = (await db.OfferConsents.SingleAsync(c => c.UserId == "u1")).UnsubscribeToken;
        var kari = mail.Sent.Single(m => m.To == "kari@test.example");
        Assert.Equal("Tilbud fra Klipp & Stil Frisør: 20 % på farge torsdag", kari.Subject);
        Assert.Contains($"/tilbud/avmeld?kode={karisToken}", kari.Body);
        Assert.Contains("Gjelder til og med 31. desember 2099", kari.Body);
        Assert.Contains("/klipp-og-stil-frisor-oslo", kari.Body);
        var campaign = await db.OfferCampaigns.SingleAsync();
        Assert.Equal(2, campaign.Recipients);
    }

    // check if a third offer in the same month is refused (the promise at booking), and a new month opens again
    [Fact]
    public async Task Send_ThirdInAMonth_IsRefused()
    {
        await using var db = await CreateSeededDbAsync();
        await AddCustomersAsync(db);
        var offers = new OfferService(db, new FakeEmailService());

        Assert.Equal(2, (await offers.SendAsync(KlippOgStil, Offer(), Now)).Sent);
        Assert.Equal(2, (await offers.SendAsync(KlippOgStil, Offer(), Now.AddDays(1))).Sent);
        var third = await offers.SendAsync(KlippOgStil, Offer(), Now.AddDays(2));
        var panel = await offers.GetPanelAsync(KlippOgStil, Now.AddDays(2));

        Assert.Null(third.Sent);
        Assert.Contains("denne måneden", third.Error);
        Assert.False(panel.CanSend);
        Assert.Equal(2, panel.SentThisMonth);
        Assert.Equal(2, panel.History.Count);
        // 1 January in Oslo
        Assert.True((await offers.GetPanelAsync(KlippOgStil, new DateTime(2099, 12, 31, 23, 30, 0, DateTimeKind.Utc))).CanSend);
    }

    // check if nothing is sent without customers, from a hidden page, or with a wrong text or date
    [Fact]
    public async Task Send_WithoutCustomersHiddenOrWrongInput_IsRefused()
    {
        await using var db = await CreateSeededDbAsync();
        var mail = new FakeEmailService();
        var offers = new OfferService(db, mail);

        Assert.Contains("Ingen kunder", (await offers.SendAsync(KlippOgStil, Offer(), Now)).Error);
        await AddCustomersAsync(db);
        Assert.Contains("overskrift", (await offers.SendAsync(KlippOgStil, Offer() with { Title = "a" }, Now)).Error);
        Assert.Contains("tilbudet gjelder", (await offers.SendAsync(KlippOgStil, Offer() with { Text = "kort" }, Now)).Error);
        Assert.Contains("Gjelder til",
            (await offers.SendAsync(KlippOgStil, Offer() with { ValidUntil = new DateOnly(2099, 12, 1) }, Now)).Error);
        (await db.Businesses.SingleAsync(b => b.Id == KlippOgStil)).IsHidden = true;
        await db.SaveChangesAsync();
        Assert.Contains("synlig", (await offers.SendAsync(KlippOgStil, Offer(), Now)).Error);

        Assert.Empty(mail.Sent);
        Assert.False(await db.OfferCampaigns.AnyAsync());
    }
}
