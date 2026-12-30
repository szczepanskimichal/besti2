using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

// "Velg bakgrunn for siden": only BESTI's own backgrounds, Classic = nothing stored
public class PageThemeTests
{
    private static readonly Guid KlippId = new("11111111-1111-1111-1111-111111111111");

    // check if a BESTI background is saved and shown, Classic clears it, and anything else is refused
    [Fact]
    public async Task SetPageThemeAsync_OnlyBestiBackgrounds()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var service = new BusinessService(db, new FakeGeocodingService(), new FakeImageStorage());

        Assert.True(await service.SetPageThemeAsync(KlippId, "Rosa"));
        Assert.Equal("Rosa", (await service.GetByIdAsync(KlippId))!.PageTheme);

        Assert.False(await service.SetPageThemeAsync(KlippId, "#ff00aa"));
        Assert.False(await service.SetPageThemeAsync(Guid.NewGuid(), "Lin"));
        Assert.Equal("Rosa", (await db.Businesses.AsNoTracking().SingleAsync(b => b.Id == KlippId)).PageTheme);

        Assert.True(await service.SetPageThemeAsync(KlippId, "Classic"));
        Assert.Null((await service.GetByIdAsync(KlippId))!.PageTheme);
    }
}
