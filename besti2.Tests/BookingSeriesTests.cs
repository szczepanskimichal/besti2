using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

public class BookingSeriesTests
{
    private static readonly Guid Klipp = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Herreklipp = new("a1111111-0000-0000-0000-000000000002");
    private static readonly Guid Ingrid = new("b1111111-0000-0000-0000-000000000001");

    // Monday 7 January 2030 09:00 UTC (10:00 in Oslo)
    private static readonly DateTime Now = new(2030, 1, 7, 9, 0, 0, DateTimeKind.Utc);

    private static async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static Booking Visit(DateTime startUtc, string? userId = "kunde-1") => new()
    {
        Id = Guid.NewGuid(),
        StartUtc = startUtc,
        EndUtc = startUtc.AddMinutes(30),
        CreatedUtc = Now.AddDays(-1),
        CustomerName = "Ola Nordmann",
        CustomerPhone = "+4790000000",
        CustomerEmail = "ola@test.example",
        CustomerUserId = userId,
        Status = BookingStatus.Bekreftet,
        ServiceId = Herreklipp,
        EmployeeId = Ingrid
    };

    private static BookingSeriesService Service(AppDbContext db, FakeEmailService? email = null) =>
        new(db, email ?? new FakeEmailService(), NullLogger<BookingSeriesService>.Instance);

    // check if every 4 weeks for half a year gives 6 visits at the same Oslo time (also after summer time starts),
    // and a taken time is skipped and listed instead of double-booked
    [Fact]
    public async Task Make_SameLocalTime_SkipsTaken()
    {
        await using var db = await CreateDbAsync();
        var first = Visit(new DateTime(2030, 1, 8, 9, 0, 0, DateTimeKind.Utc)); // Tuesday 10:00 Oslo
        db.Bookings.Add(first);
        // Someone else already has Ingrid on 2 April (4 weeks x 3), 10:00 Oslo = 08:00 UTC in summer time
        db.Bookings.Add(Visit(new DateTime(2030, 4, 2, 8, 0, 0, DateTimeKind.Utc), "annen"));
        await db.SaveChangesAsync();
        var email = new FakeEmailService();

        var (result, error) = await Service(db, email).MakeAsync(Klipp, first.Id, 4, Now);

        Assert.Null(error);
        Assert.Equal(5, result!.Created.Count);
        Assert.Equal(new DateTime(2030, 4, 2, 8, 0, 0, DateTimeKind.Utc), Assert.Single(result.Conflicts));
        Assert.Contains(new DateTime(2030, 4, 30, 8, 0, 0, DateTimeKind.Utc), result.Created);
        Assert.Contains(new DateTime(2030, 2, 5, 9, 0, 0, DateTimeKind.Utc), result.Created);
        Assert.All(db.Bookings.Where(b => b.CustomerUserId == "kunde-1"), b => Assert.NotNull(b.SeriesId));
        // One e-mail and one bell for the whole series
        Assert.Single(email.Sent);
        Assert.Single(db.Notifications);

        var (again, againError) = await Service(db).MakeAsync(Klipp, first.Id, 4, Now);
        Assert.Null(again);
        Assert.Equal("Timen er allerede en fast time.", againError);
    }

    // check if the customer cancels all coming visits except those inside the free-cancel deadline
    [Fact]
    public async Task CustomerCancel_RespectsDeadline()
    {
        await using var db = await CreateDbAsync();
        var first = Visit(Now.AddHours(30));
        db.Bookings.Add(first);
        await db.SaveChangesAsync();
        await Service(db).MakeAsync(Klipp, first.Id, 2, Now.AddDays(-1));

        // 20 hours before the first visit: inside the 24-hour deadline, so only the later ones go
        var result = await Service(db).CancelByCustomerAsync("kunde-1", first.Id, Now.AddHours(10));

        Assert.Single(result!.TooLate);
        Assert.Equal(BookingStatus.Bekreftet, db.Bookings.Single(b => b.Id == first.Id).Status);
        Assert.Equal(result.Cancelled,
            db.Bookings.Count(b => b.SeriesId == first.SeriesId && b.Status == BookingStatus.Avlyst));
        Assert.True(result.Cancelled >= 12);
        Assert.Null(await Service(db).CancelByCustomerAsync("noen-andre", first.Id, Now));
    }

    // check if "Avslutt fast time" cancels only the visits after the chosen one
    [Fact]
    public async Task Stop_CancelsLaterVisitsOnly()
    {
        await using var db = await CreateDbAsync();
        var first = Visit(Now.AddDays(1));
        db.Bookings.Add(first);
        await db.SaveChangesAsync();
        var (result, _) = await Service(db).MakeAsync(Klipp, first.Id, 8, Now);
        var second = db.Bookings.Single(b => b.StartUtc == result!.Created[0]);

        var cancelled = await Service(db).StopAsync(Klipp, second.Id, Now);

        Assert.Equal(result!.Created.Count - 1, cancelled);
        Assert.Equal(BookingStatus.Bekreftet, db.Bookings.Single(b => b.Id == second.Id).Status);
        Assert.Equal(BookingStatus.Bekreftet, db.Bookings.Single(b => b.Id == first.Id).Status);
    }
}
