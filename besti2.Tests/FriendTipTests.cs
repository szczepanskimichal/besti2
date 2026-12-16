using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

public class FriendTipTests
{
    private static readonly Guid Klipp = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Herreklipp = new("a1111111-0000-0000-0000-000000000002");
    private static readonly Guid Ingrid = new("b1111111-0000-0000-0000-000000000001");
    private static readonly DateTime Now = new(2030, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private static async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var business = await db.Businesses.FirstAsync(b => b.Id == Klipp);
        business.LoyaltyVisits = 5;
        business.LoyaltyReward = "Gratis vask";
        business.LoyaltyStartUtc = Now.AddDays(-60);
        db.Users.AddRange(
            new AppUser { Id = "kari", UserName = "kari@test.example", NormalizedEmail = "KARI@TEST.EXAMPLE", FullName = "Kari Nordmann", TipsCode = "KARI123" },
            new AppUser { Id = "venn", UserName = "venn@test.example", NormalizedEmail = "VENN@TEST.EXAMPLE", FullName = "Vera Venn" });
        await db.SaveChangesAsync();
        return db;
    }

    private static Booking Visit(string userId, DateTime startUtc, string phone, string email,
        BookingStatus status = BookingStatus.Bekreftet) => new()
    {
        Id = Guid.NewGuid(),
        StartUtc = startUtc,
        EndUtc = startUtc.AddMinutes(30),
        CreatedUtc = startUtc.AddDays(-2),
        CustomerName = userId,
        CustomerPhone = phone,
        CustomerEmail = email,
        CustomerUserId = userId,
        Status = status,
        ServiceId = Herreklipp,
        EmployeeId = Ingrid
    };

    // check if a new friend through the link gives both one stamp, but only after the friend's visit
    [Fact]
    public async Task Tip_GivesBothAStampAfterTheVisit()
    {
        await using var db = await CreateDbAsync();
        db.Bookings.Add(Visit("kari", Now.AddDays(-10), "+47 911 11 111", "kari@test.example"));
        var friendVisit = Visit("venn", Now.AddDays(2), "92222222", "venn@test.example");
        db.Bookings.Add(friendVisit);
        await db.SaveChangesAsync();

        Assert.True(await FriendTips.TryAddAsync(db, friendVisit, Klipp, "kari123", Now, CancellationToken.None));
        var loyalty = new LoyaltyService(db);

        // Before the visit: only Kari's own visit
        var before = Assert.Single(await loyalty.GetMineAsync("kari", Now));
        Assert.Equal(1, before.Stamps);
        Assert.Equal("KARI123", before.TipsCode);

        var after = Assert.Single(await loyalty.GetMineAsync("kari", Now.AddDays(3)));
        Assert.Equal(2, after.Stamps);
        Assert.Equal(1, after.FriendStamps);
        var friend = Assert.Single(await loyalty.GetMineAsync("venn", Now.AddDays(3)));
        Assert.Equal(2, friend.Stamps); // the visit itself and the friend stamp
        var panel = await loyalty.GetForPanelAsync(Klipp, Now.AddDays(3));
        Assert.Equal(2, panel!.Customers.Single(c => c.CustomerUserId == "kari").Stamps);
    }

    // check if the sender cannot tip themselves, a returning customer does not count, and the code needs a visit
    [Fact]
    public async Task Tip_RefusedForSelfOldCustomerOrNoVisit()
    {
        await using var db = await CreateDbAsync();
        var invite = new FriendTips(db);
        // Kari has never been there: no invitation, no tip
        Assert.Null(await invite.GetInviteAsync("KARI123", Klipp, Now));
        db.Bookings.Add(Visit("kari", Now.AddDays(-10), "+47 911 11 111", "kari@test.example"));
        await db.SaveChangesAsync();
        Assert.Equal("Kari", (await invite.GetInviteAsync("KARI123", Klipp, Now))!.FirstName);

        // Same phone as Kari under another account
        var self = Visit("venn", Now.AddDays(2), "91111111", "annen@test.example");
        db.Bookings.Add(self);
        await db.SaveChangesAsync();
        Assert.False(await FriendTips.TryAddAsync(db, self, Klipp, "KARI123", Now, CancellationToken.None));

        // An old customer of the business (visited before) does not count
        db.Bookings.Add(Visit("venn", Now.AddDays(-30), "93333333", "venn@test.example"));
        var again = Visit("venn", Now.AddDays(3), "93333333", "venn@test.example");
        db.Bookings.Add(again);
        await db.SaveChangesAsync();
        Assert.False(await FriendTips.TryAddAsync(db, again, Klipp, "KARI123", Now, CancellationToken.None));
        Assert.Empty(db.FriendTips);
    }

    // check if one sender can bring at most 5 friends a month
    [Fact]
    public async Task Tip_MaxFivePerMonth()
    {
        await using var db = await CreateDbAsync();
        db.Bookings.Add(Visit("kari", Now.AddDays(-10), "91111111", "kari@test.example"));
        await db.SaveChangesAsync();
        var added = 0;
        for (var i = 0; i < 7; i++)
        {
            var id = $"venn{i}";
            db.Users.Add(new AppUser { Id = id, UserName = $"{id}@test.example" });
            var visit = Visit(id, Now.AddDays(2).AddHours(i), $"9400000{i}", $"{id}@test.example");
            db.Bookings.Add(visit);
            await db.SaveChangesAsync();
            if (await FriendTips.TryAddAsync(db, visit, Klipp, "KARI123", Now, CancellationToken.None))
            {
                added++;
            }
        }

        Assert.Equal(5, added);
    }
}
