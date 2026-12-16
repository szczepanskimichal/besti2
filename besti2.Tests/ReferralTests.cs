using besti2.Application.Businesses;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace besti2.Tests;

// "Anbefal BESTI til en kollega": the code, the sign-up with it, and who counts
public class ReferralTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");

    private static (BusinessRegistrationService Service, AppDbContext Db) CreateService()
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
        db.Database.EnsureCreated();
        return (new BusinessRegistrationService(db, provider.GetRequiredService<UserManager<AppUser>>(),
            new FakeGeocodingService(), new FakeEmailService(), "http://localhost:3000"), db);
    }

    private static RegisterBusinessRequest Colleague(string? code) => new(
        "Kollega Negler", "912345688", "Negler", "eier@kollega.example",
        "+4790000001", "Testveien 1", "0150", "Oslo", "Test123!", AcceptDataProcessing: true, ReferralCode: code);

    // check if the code is made once, is 6 easy-to-read characters and stays the same
    [Fact]
    public async Task GetMine_MakesCodeOnce()
    {
        var (_, db) = CreateService();
        var referrals = new Referrals(db);

        var first = await referrals.GetMineAsync(KlippOgStil, DateTime.UtcNow);
        var again = await referrals.GetMineAsync(KlippOgStil, DateTime.UtcNow);

        Assert.NotNull(first);
        Assert.Matches("^[A-HJ-KM-NP-Z2-9]{6}$", first.Code);
        Assert.Equal(first.Code, again!.Code);
        Assert.Equal(0, first.Counted);
    }

    // check if signing up with the link (any case, spaces) saves who recommended, and a wrong code is ignored
    [Fact]
    public async Task Register_WithCode_SavesReferrer()
    {
        var (service, db) = CreateService();
        var code = (await new Referrals(db).GetMineAsync(KlippOgStil, DateTime.UtcNow))!.Code;

        var result = await service.RegisterAsync(Colleague($" {code.ToLowerInvariant()} "));
        var wrong = await service.RegisterAsync(Colleague("FEIL99") with
        {
            OrgNumber = "912345696", Email = "eier@annen.example"
        });

        Assert.True(result.Success);
        Assert.True(wrong.Success);
        Assert.Equal(KlippOgStil, (await db.Businesses.SingleAsync(b => b.OrgNumber == "912345688")).ReferredByBusinessId);
        Assert.Null((await db.Businesses.SingleAsync(b => b.OrgNumber == "912345696")).ReferredByBusinessId);
    }

    // check if a referral first waits, and counts once the colleague is approved and has had a completed visit
    [Fact]
    public async Task Counted_AfterApprovalAndFirstVisit()
    {
        var (service, db) = CreateService();
        var referrals = new Referrals(db);
        var code = (await referrals.GetMineAsync(KlippOgStil, DateTime.UtcNow))!.Code;
        await service.RegisterAsync(Colleague(code));
        var colleague = await db.Businesses.SingleAsync(b => b.OrgNumber == "912345688");

        var waiting = await referrals.GetMineAsync(KlippOgStil, DateTime.UtcNow);

        colleague.ApprovedUtc = DateTime.UtcNow;
        var serviceItem = new Service
        {
            Id = Guid.NewGuid(), BusinessId = colleague.Id, Name = "Nytt sett", DurationMinutes = 60
        };
        db.Services.Add(serviceItem);
        var employee = await db.Employees.FirstAsync(e => e.BusinessId == colleague.Id);
        db.Bookings.Add(new Booking
        {
            Id = Guid.NewGuid(), StartUtc = DateTime.UtcNow.AddDays(-1), EndUtc = DateTime.UtcNow.AddDays(-1).AddHours(1),
            CreatedUtc = DateTime.UtcNow.AddDays(-3), CustomerName = "Kari", CustomerPhone = "+4790000002",
            CustomerEmail = "", Status = BookingStatus.Bekreftet, ServiceId = serviceItem.Id, EmployeeId = employee.Id
        });
        await db.SaveChangesAsync();
        var counted = await referrals.GetMineAsync(KlippOgStil, DateTime.UtcNow);

        Assert.Equal(0, waiting!.Counted);
        Assert.Equal(1, waiting.Waiting);
        Assert.Equal(1, counted!.Counted);
        Assert.Equal(0, counted.Waiting);
        Assert.Equal(1, counted.FreeMonths);
    }

    // check if the public line shows only an open business, and nothing for a bad code
    [Fact]
    public async Task Referrer_OnlyOpenBusiness()
    {
        var (_, db) = CreateService();
        var referrals = new Referrals(db);
        var code = (await referrals.GetMineAsync(KlippOgStil, DateTime.UtcNow))!.Code;

        var open = await referrals.GetReferrerAsync(code);
        Assert.Null(await referrals.GetReferrerAsync("<script>"));
        (await db.Businesses.SingleAsync(b => b.Id == KlippOgStil)).IsHidden = true;
        await db.SaveChangesAsync();

        Assert.Equal("Klipp & Stil Frisør", open!.BusinessName);
        Assert.Null(await referrals.GetReferrerAsync(code));
    }
}
