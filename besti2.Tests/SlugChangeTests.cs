using besti2.Domain.Entities;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

// "Adresse til siden": the admin gives a firm a shorter address and the old one keeps working
public class SlugChangeTests
{
    private static readonly Guid KlippId = new("11111111-1111-1111-1111-111111111111");

    private static async Task<(AppDbContext Db, BusinessService Service)> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return (db, new BusinessService(db, new FakeGeocodingService(), new FakeImageStorage()));
    }

    // check if the new address shows the page and the old one points to it
    [Fact]
    public async Task ChangeSlugAsync_OldAddressRedirects()
    {
        var (db, service) = await CreateAsync();
        var old = (await db.Businesses.SingleAsync(b => b.Id == KlippId)).Slug;

        Assert.Null(await service.ChangeSlugAsync(KlippId, " Klipp-Og-Stil "));

        Assert.NotNull(await service.GetBySlugAsync("klipp-og-stil"));
        Assert.Null(await service.GetBySlugAsync(old));
        Assert.Equal("klipp-og-stil", await service.FindRedirectSlugAsync(old));

        // a second change: both old addresses lead to the newest one
        Assert.Null(await service.ChangeSlugAsync(KlippId, "klipp"));
        Assert.Equal("klipp", await service.FindRedirectSlugAsync(old));
        Assert.Equal("klipp", await service.FindRedirectSlugAsync("klipp-og-stil"));

        // back to an address it had: the page again, not a redirect
        Assert.Null(await service.ChangeSlugAsync(KlippId, old));
        Assert.Null(await service.FindRedirectSlugAsync(old));
        Assert.Equal(old, await service.FindRedirectSlugAsync("klipp"));
        await db.DisposeAsync();
    }

    // check if bad, reserved and taken addresses are refused
    [Fact]
    public async Task ChangeSlugAsync_RefusesBadOrTakenAddresses()
    {
        var (db, service) = await CreateAsync();
        var other = await db.Businesses.FirstAsync(b => b.Id != KlippId);

        Assert.NotNull(await service.ChangeSlugAsync(KlippId, "stenseth studio"));
        Assert.NotNull(await service.ChangeSlugAsync(KlippId, "-klipp"));
        Assert.NotNull(await service.ChangeSlugAsync(KlippId, "admin"));
        Assert.NotNull(await service.ChangeSlugAsync(KlippId, other.Slug));
        Assert.NotNull(await service.ChangeSlugAsync(Guid.NewGuid(), "ny-adresse"));

        // an old address of another firm stays with that firm
        var otherOld = other.Slug;
        Assert.Null(await service.ChangeSlugAsync(other.Id, "annen-bedrift"));
        Assert.NotNull(await service.ChangeSlugAsync(KlippId, otherOld));
        Assert.False(await db.BusinessSlugRedirects.AnyAsync(r => r.BusinessId == KlippId));

        // a new firm never gets an address that still redirects
        Assert.NotEqual(otherOld, await BusinessSlugs.NewAsync(db, other.Name, other.City, CancellationToken.None));
        await db.DisposeAsync();
    }
}
