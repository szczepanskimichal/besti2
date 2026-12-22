using besti2.Application.Admin;
using besti2.Application.Businesses;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace besti2.Tests;

// "Vi setter opp alt for deg": BESTI makes the page from the price list, the owner takes it over with a link
public class BusinessSetupTests
{
    private const string Prices = "Herreklipp; 30; 450\nFarge og klipp; 1 t 30 min; fra 1 290 kr\n\n# kommentar\nKonsultasjon; 15; etter avtale";

    private sealed record Setup(
        BusinessSetupService Service,
        BusinessRegistrationService Registration,
        AppDbContext Db,
        UserManager<AppUser> Users,
        FakeEmailService Mail);

    private static Setup CreateSetup()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
        services.AddIdentityCore<AppUser>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddTokenProvider<EmailTokenProvider<AppUser>>(TokenOptions.DefaultProvider);
        var provider = services.BuildServiceProvider();
        var db = provider.GetRequiredService<AppDbContext>();
        var users = provider.GetRequiredService<UserManager<AppUser>>();
        var mail = new FakeEmailService();
        return new Setup(
            new BusinessSetupService(db, users, new FakeGeocodingService(), mail, "http://localhost:3000",
                new FakeBusinessRegistry()),
            new BusinessRegistrationService(db, users, new FakeGeocodingService(), new FakeEmailService(),
                "http://localhost:3000"),
            db, users, mail);
    }

    private static AdminSetupRequest Salon() => new("Lilis Frisør", "912345688", "Frisor", "+4790000001",
        "Storgata 1", "2815", "Gjøvik", null, Prices, "E-post fra BESTI");

    // The token is only in the e-mail: read it from the link
    private static string TokenFrom(FakeEmailService mail) =>
        Uri.UnescapeDataString(mail.Sent.Last().Body.Split("kode=")[1].Split('\n')[0].Trim());

    // check if the usual ways of writing a price list are read
    [Theory]
    [InlineData("Herreklipp; 30; 450", 30, 450.0, "FastPris")]
    [InlineData("Herreklipp | 30 min | 450 kr", 30, 450.0, "FastPris")]
    [InlineData("Herreklipp\t45\t1 290,-", 45, 1290.0, "FastPris")]
    [InlineData("Farge; 1 t 30 min; kr 1.290", 90, 1290.0, "FastPris")]
    [InlineData("Farge; 1,5 t; 399,50", 90, 399.5, "FastPris")]
    [InlineData("Konsultasjon; 15; etter avtale", 15, null, "EtterAvtale")]
    [InlineData("Konsultasjon; 15", 15, null, "EtterAvtale")]
    public void PriceList_ReadsCommonFormats(string line, int minutes, double? price, string priceType)
    {
        var (services, error) = PriceList.Parse(line);

        Assert.Null(error);
        var service = Assert.Single(services);
        Assert.Equal(minutes, service.DurationMinutes);
        Assert.Equal(price is null ? null : (decimal)price.Value, service.PriceNok);
        Assert.Equal(priceType, service.PriceType);
    }

    // check if a wrong line is named, so BESTI knows what to fix
    [Theory]
    [InlineData("Herreklipp; 30; 450\nFarge; 33; 900", "Linje 2")]
    [InlineData("Herreklipp 30 450", "Linje 1")]
    [InlineData("Herreklipp; 30; gratis?", "Linje 1")]
    [InlineData("", "minst én tjeneste")]
    [InlineData("Klipp; 30; 450\nklipp; 45; 500", "to ganger")]
    public void PriceList_WrongLine_SaysWhere(string text, string expected)
    {
        var (services, error) = PriceList.Parse(text);

        Assert.Empty(services);
        Assert.Contains(expected, error);
    }

    // check if a set-up page is hidden, approved, verified and has the services from the price list
    [Fact]
    public async Task CreateAsync_MakesHiddenPageWithServices()
    {
        var s = CreateSetup();

        var result = await s.Service.CreateAsync(Salon());

        Assert.Null(result.Error);
        var business = await s.Db.Businesses.SingleAsync(b => b.Id == result.BusinessId);
        Assert.True(business.IsHidden);
        Assert.NotNull(business.ApprovedUtc);
        Assert.NotNull(business.VerifiedUtc);
        Assert.Null(business.DataProcessingAcceptedUtc);
        Assert.Equal("E-post fra BESTI", business.ReferralSource);
        var services = await s.Db.Services.Where(x => x.BusinessId == business.Id).OrderBy(x => x.Name).ToListAsync();
        Assert.Equal(["Farge og klipp", "Herreklipp", "Konsultasjon"], services.Select(x => x.Name));
        Assert.Equal(PriceList.FromPriceNote, services[0].Description);
        Assert.Equal(PriceType.EtterAvtale, services[2].PriceType);
        Assert.Single(s.Db.Employees.Where(e => e.BusinessId == business.Id));
        Assert.Equal(5, s.Db.OpeningHours.Count(h => h.BusinessId == business.Id));
        Assert.False(await s.Db.Users.AnyAsync());
    }

    // check if a wrong price list saves nothing at all
    [Fact]
    public async Task CreateAsync_WrongPriceList_SavesNothing()
    {
        var s = CreateSetup();

        var result = await s.Service.CreateAsync(Salon() with { PriceList = "Herreklipp; 31; 450" });

        Assert.Null(result.BusinessId);
        Assert.Contains("Linje 1", result.Error);
        Assert.False(await s.Db.Businesses.AnyAsync(b => b.OrgNumber == "912345688"));
    }

    // check the whole way: link to the owner, the owner sees the page, chooses a password and the page is shown
    [Fact]
    public async Task InviteAndTakeOver_OwnerGetsTheVisiblePage()
    {
        var s = CreateSetup();
        var id = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;

        Assert.Null(await s.Service.InviteOwnerAsync(id, " Eier@Lilis.example ", DateTime.UtcNow));
        var (to, subject, _) = s.Mail.Sent.Single();
        Assert.Equal("eier@lilis.example", to);
        Assert.Equal("Lilis Frisør er klar på BESTI", subject);
        var token = TokenFrom(s.Mail);

        var invite = await s.Service.GetInviteAsync(token, DateTime.UtcNow);
        Assert.NotNull(invite);
        Assert.Equal("eier@lilis.example", invite.Email);
        Assert.Equal(3, invite.Services.Count);

        Assert.Null(await s.Service.TakeOverAsync(token, new TakeOverRequest("Test123!", true), DateTime.UtcNow));

        var owner = await s.Users.FindByEmailAsync("eier@lilis.example");
        Assert.NotNull(owner);
        Assert.True(owner.EmailConfirmed);
        Assert.Equal(id, owner.BusinessId);
        Assert.True(await s.Users.CheckPasswordAsync(owner, "Test123!"));
        var business = await s.Db.Businesses.SingleAsync(b => b.Id == id);
        Assert.False(business.IsHidden);
        Assert.NotNull(business.DataProcessingAcceptedUtc);
        Assert.Null(business.OwnerInviteTokenHash);
        // The link works only once
        Assert.Null(await s.Service.GetInviteAsync(token, DateTime.UtcNow));
        Assert.NotNull(await s.Service.TakeOverAsync(token, new TakeOverRequest("Test123!", true), DateTime.UtcNow));
    }

    // check "Forslag til {Firma}": a page set up without a phone opens with its preview link only until it is taken over,
    // and the take-over asks for the phone number
    [Fact]
    public async Task Preview_WithoutPhone_WorksUntilTakeOver()
    {
        var s = CreateSetup();
        var pages = new BusinessService(s.Db, new FakeGeocodingService(), new FakeImageStorage());
        var id = (await s.Service.CreateAsync(Salon() with { Phone = " " })).BusinessId!.Value;
        var business = await s.Db.Businesses.SingleAsync(b => b.Id == id);
        Assert.Equal("", business.PhoneNumber);
        var preview = await s.Service.PreviewTokenAsync(id);
        Assert.Equal(business.PreviewToken, preview);
        Assert.Equal(preview, await s.Service.PreviewTokenAsync(id)); // the same link every time

        var page = await pages.GetPreviewAsync(business.Slug, preview!);
        Assert.NotNull(page);
        Assert.Equal(3, page.Services.Count);
        Assert.Null(await pages.GetPreviewAsync(business.Slug, "feil-kode"));
        Assert.Null(await pages.GetBySlugAsync(business.Slug)); // still hidden for everyone else

        Assert.Null(await s.Service.InviteOwnerAsync(id, "eier@lilis.example", DateTime.UtcNow));
        var token = TokenFrom(s.Mail);
        Assert.True((await s.Service.GetInviteAsync(token, DateTime.UtcNow))!.NeedsPhone);
        Assert.Contains("telefonnummer",
            await s.Service.TakeOverAsync(token, new TakeOverRequest("Test123!", true), DateTime.UtcNow));
        Assert.Null(await s.Service.TakeOverAsync(token, new TakeOverRequest("Test123!", true, "912 34 567"),
            DateTime.UtcNow));

        await s.Db.Entry(business).ReloadAsync();
        Assert.Equal("912 34 567", business.PhoneNumber);
        Assert.Null(business.PreviewToken);
        Assert.Null(await pages.GetPreviewAsync(business.Slug, preview!));
        Assert.Null(await s.Service.PreviewTokenAsync(id));
    }

    // check if BESTI can write the description of a page nobody owns, and not after the owner took it over
    [Fact]
    public async Task SetDescription_OnlyBeforeTakeOver()
    {
        var s = CreateSetup();
        var id = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;
        Assert.True(await s.Service.IsUnclaimedAsync(id));

        Assert.Null(await s.Service.SetDescriptionAsync(id, "  Hårsalong på Hov med fokus på farge.  "));
        var business = await s.Db.Businesses.SingleAsync(b => b.Id == id);
        Assert.Equal("Hårsalong på Hov med fokus på farge.", business.Description);
        Assert.Contains("1000", await s.Service.SetDescriptionAsync(id, new string('a', 1001)));
        Assert.Null(await s.Service.SetDescriptionAsync(id, " "));
        await s.Db.Entry(business).ReloadAsync();
        Assert.Null(business.Description);

        await s.Service.InviteOwnerAsync(id, "eier@lilis.example", DateTime.UtcNow);
        Assert.Null(await s.Service.TakeOverAsync(TokenFrom(s.Mail), new TakeOverRequest("Test123!", true),
            DateTime.UtcNow));
        Assert.False(await s.Service.IsUnclaimedAsync(id));
        Assert.Equal(BusinessSetupService.NotUnclaimed, await s.Service.SetDescriptionAsync(id, "Ny tekst"));
        Assert.False(await s.Service.IsUnclaimedAsync(Guid.NewGuid()));
    }

    // check if BESTI can set up a page without an org number (no badge), and a wrong one is still refused
    [Fact]
    public async Task CreateAsync_WithoutOrgNumber_Works()
    {
        var s = CreateSetup();
        var result = await s.Service.CreateAsync(Salon() with { OrgNumber = "" });
        var business = await s.Db.Businesses.SingleAsync(b => b.Id == result.BusinessId);
        Assert.Null(business.OrgNumber);
        Assert.Null(business.VerifiedUtc);
        Assert.NotNull((await s.Service.CreateAsync(Salon() with { OrgNumber = "123", BusinessName = "X" })).Error);
    }

    // check if a wrong phone number is still refused when one is typed
    [Fact]
    public async Task CreateAsync_WrongPhone_Fails()
    {
        var s = CreateSetup();
        Assert.Contains("telefonnummer", (await s.Service.CreateAsync(Salon() with { Phone = "12" })).Error);
    }

    // check if the agreement, a weak password and an old link stop the take-over
    [Fact]
    public async Task TakeOver_WithoutAgreementWeakPasswordOrOldLink_IsRefused()
    {
        var s = CreateSetup();
        var id = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;
        await s.Service.InviteOwnerAsync(id, "eier@lilis.example", DateTime.UtcNow);
        var token = TokenFrom(s.Mail);

        Assert.Contains("databehandleravtalen",
            await s.Service.TakeOverAsync(token, new TakeOverRequest("Test123!", false), DateTime.UtcNow));
        Assert.Contains("Passordet",
            await s.Service.TakeOverAsync(token, new TakeOverRequest("abc", true), DateTime.UtcNow));
        Assert.Contains("utløpt", await s.Service.TakeOverAsync(token, new TakeOverRequest("Test123!", true),
            DateTime.UtcNow.AddDays(BusinessSetupService.InviteDays + 1)));
        Assert.False(await s.Db.Users.AnyAsync());
        Assert.True((await s.Db.Businesses.SingleAsync(b => b.Id == id)).IsHidden);
    }

    // check if an address that already has a BESTI account cannot get the link (one login, one role)
    [Fact]
    public async Task InviteOwner_AddressWithAccount_IsRefused()
    {
        var s = CreateSetup();
        var id = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;
        await s.Users.CreateAsync(new AppUser { UserName = "kari@kunde.example", Email = "kari@kunde.example" });

        var error = await s.Service.InviteOwnerAsync(id, "kari@kunde.example", DateTime.UtcNow);

        Assert.Contains("allerede en BESTI-konto", error);
        Assert.Empty(s.Mail.Sent);
    }

    // check if a sign-up with the same org number does not delete the page BESTI made
    [Fact]
    public async Task Register_SameOrgNumber_KeepsTheSetUpPage()
    {
        var s = CreateSetup();
        var id = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;

        var result = await s.Registration.RegisterAsync(new RegisterBusinessRequest("Lilis Frisør", "912345688",
            "Frisor", "eier@lilis.example", "+4790000001", "Storgata 1", "2815", "Gjøvik", "Test123!",
            AcceptDataProcessing: true));

        Assert.False(result.Success);
        Assert.Contains("BESTI har allerede satt opp", result.Error);
        Assert.True(await s.Db.Businesses.AnyAsync(b => b.Id == id));
    }

    // check if /admin shows "UtenEier", and a page without an owner can be deleted (but not one with an owner)
    [Fact]
    public async Task Admin_SeesUtenEierAndCanDeleteOnlyUnclaimed()
    {
        var s = CreateSetup();
        var id = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;
        var admin = new AdminService(s.Db);

        var row = (await admin.GetBusinessesAsync(null, null, DateTime.UtcNow)).Single(r => r.Id == id);
        Assert.Equal("UtenEier", row.Status);

        Assert.True(await s.Registration.DeleteUnclaimedByIdAsync(id));
        Assert.False(await s.Db.Businesses.AnyAsync(b => b.Id == id));
        Assert.False(await s.Db.Services.AnyAsync(x => x.BusinessId == id));

        var second = (await s.Service.CreateAsync(Salon())).BusinessId!.Value;
        await s.Service.InviteOwnerAsync(second, "eier@lilis.example", DateTime.UtcNow);
        await s.Service.TakeOverAsync(TokenFrom(s.Mail), new TakeOverRequest("Test123!", true), DateTime.UtcNow);
        Assert.False(await s.Registration.DeleteUnclaimedByIdAsync(second));
    }
}
