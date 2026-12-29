using besti2.Application.Admin;
using besti2.Application.Businesses;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

// The firm's own headings for services (Vipper, Bryn, Negler …)
public class ServiceCategoryTests
{
    private static readonly Guid KlippId = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DameklippId = new("a1111111-0000-0000-0000-000000000001");

    private static async Task<(AppDbContext Db, BusinessService Service)> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return (db, new BusinessService(db, new FakeGeocodingService(), new FakeImageStorage()));
    }

    // check if a new service keeps its category, tidied up, and the business page returns it
    [Fact]
    public async Task AddServiceAsync_SavesCleanCategory()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        var error = await service.AddServiceAsync(KlippId,
            new CreateServiceRequest("Vippeløft", null, 60, 790, "FastPris", Category: "  vipper  "));

        Assert.Null(error);
        var page = await service.GetByIdAsync(KlippId);
        Assert.Equal("Vipper", page!.Services.Single(s => s.Name == "Vippeløft").Category);
        Assert.Null(page.Services.Single(s => s.Name == "Dameklipp").Category);
    }

    // check if editing sets and clears the category, and a too long one is refused
    [Fact]
    public async Task UpdateServiceAsync_SetsAndClearsCategory()
    {
        var (db, service) = await CreateAsync();
        await using var _ = db;

        Assert.Null(await service.UpdateServiceAsync(KlippId, DameklippId,
            new CreateServiceRequest("Dameklipp", null, 45, 690, "FastPris", Category: "Klipp")));
        Assert.Equal("Klipp", (await db.Services.SingleAsync(s => s.Id == DameklippId)).Category);

        Assert.Null(await service.UpdateServiceAsync(KlippId, DameklippId,
            new CreateServiceRequest("Dameklipp", null, 45, 690, "FastPris", Category: " ")));
        Assert.Null((await db.Services.AsNoTracking().SingleAsync(s => s.Id == DameklippId)).Category);

        var error = await service.UpdateServiceAsync(KlippId, DameklippId,
            new CreateServiceRequest("Dameklipp", null, 45, 690, "FastPris", Category: new string('x', 61)));
        Assert.Contains("60 tegn", error);
    }

    // check if a heading line in the admin price list puts the services under it in that category
    [Fact]
    public void PriceList_HeadingLine_SetsCategory()
    {
        var (services, error) = PriceList.Parse("Konsultasjon; 15\nVipper:\nVippeløft; 60; 790\nBryn:\nBrynsfarge; 20; 250\nBrynsforming; 20; 300");

        Assert.Null(error);
        Assert.Equal(new string?[] { null, "Vipper", "Bryn", "Bryn" }, services.Select(s => s.Category));
    }
}
