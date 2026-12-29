using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

// The firm's own look: "Bruk som forsidebilde"
public class CoverImageTests
{
    private static readonly Guid KlippId = new("11111111-1111-1111-1111-111111111111");

    private static async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    // check if the chosen photo becomes the first (the cover) and the others keep their order
    [Fact]
    public async Task SetCoverImageAsync_PutsPhotoFirst()
    {
        await using var db = await CreateDbAsync();
        var ids = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < ids.Length; i++)
        {
            db.BusinessImages.Add(new BusinessImage
            {
                Id = ids[i], BusinessId = KlippId, Kind = ImageKind.Galleri, FileName = $"{i}.webp", SortOrder = i,
                CreatedUtc = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();
        var images = new BusinessImageService(db, new FakeImageStorage());

        Assert.True(await images.SetCoverImageAsync(KlippId, ids[2]));
        Assert.False(await images.SetCoverImageAsync(new Guid("22222222-2222-2222-2222-222222222222"), ids[0]));

        var page = await new BusinessService(db, new FakeGeocodingService(), new FakeImageStorage()).GetByIdAsync(KlippId);
        Assert.Equal(new[] { ids[2], ids[0], ids[1] }, page!.Gallery.Select(g => g.Id));
    }
}
