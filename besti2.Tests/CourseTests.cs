using besti2.Application.Bookings;
using besti2.Application.Businesses;
using besti2.Application.Courses;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using besti2.Infrastructure.Services.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// Kurs and group classes: one course date, many customers, until it is full
public class CourseTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid HerreklippId = new("a1111111-0000-0000-0000-000000000002");
    private static readonly Guid DameklippId = new("a1111111-0000-0000-0000-000000000001");
    private static readonly Guid IngridId = new("b1111111-0000-0000-0000-000000000001");

    // A Monday a few weeks ahead (course dates can be added at most a year ahead)
    private static readonly DateOnly Monday = NextMonday();

    private static DateOnly NextMonday()
    {
        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(21);
        while (day.DayOfWeek != DayOfWeek.Monday)
        {
            day = day.AddDays(1);
        }

        return day;
    }

    // Herreklipp becomes a kurs with three places
    private static async Task<AppDbContext> CreateDbWithCourseAsync(int places = 3)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        (await db.Services.FindAsync(HerreklippId))!.MaxParticipants = places;
        await db.SaveChangesAsync();
        return db;
    }

    private static async Task<PanelCourseDateDto> AddCourseDateAsync(AppDbContext db, int days = 1)
    {
        var result = await new CourseService(db).CreateAsync(KlippOgStil, HerreklippId,
            new CreateCourseDateRequest(IngridId, Monday, new TimeOnly(10, 0), new TimeOnly(12, 0), days));
        Assert.NotNull(result);
        Assert.Null(result.Error);
        return result.CourseDate!;
    }

    private static CreateBookingRequest Place(PanelCourseDateDto date, int n) => new(HerreklippId, IngridId,
        date.StartUtc, $"Kunde {n}", "+4790000000", $"kunde{n}@test.example", false, CourseDateId: date.Id);

    // check if several customers get a place on the same date, and the next one is told it is full
    [Fact]
    public async Task CreateAsync_CourseDate_TakesPlacesUntilFull()
    {
        await using var db = await CreateDbWithCourseAsync(places: 3);
        var date = await AddCourseDateAsync(db, days: 2);
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        for (var n = 1; n <= 3; n++)
        {
            Assert.Equal(CreateBookingOutcome.Created, (await bookings.CreateAsync(Place(date, n))).Outcome);
        }

        var full = await bookings.CreateAsync(Place(date, 4));

        Assert.Equal(CreateBookingOutcome.Invalid, full.Outcome);
        Assert.Contains("fullt", full.Error);
        var saved = await db.Bookings.ToListAsync();
        Assert.Equal(3, saved.Count);
        Assert.All(saved, b => Assert.Equal(date.EndUtc, b.EndUtc)); // both days
        var coming = Assert.Single((await new CourseService(db).GetComingAsync(HerreklippId))!);
        Assert.Equal(0, coming.PlacesLeft);
        var panel = Assert.Single((await new CourseService(db).GetForPanelAsync(KlippOgStil, HerreklippId))!);
        Assert.Equal(3, panel.Participants.Count);
    }

    // check if a kurs cannot be booked on a free time, only with a course date
    [Fact]
    public async Task CreateAsync_CourseWithoutDate_IsRefused()
    {
        await using var db = await CreateDbWithCourseAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);

        var result = await bookings.CreateAsync(new CreateBookingRequest(HerreklippId, IngridId,
            SlotCalculatorAt(Monday, 10), "Kari", "+4790000000", "kari@test.example", false));

        Assert.Equal(CreateBookingOutcome.Invalid, result.Outcome);
        Assert.Empty((await new AvailabilityService(db).GetFreeSlotsAsync(HerreklippId, IngridId, Monday))!);
    }

    // check if the teacher is busy for other services during each course day, but free outside the course hours
    [Fact]
    public async Task FreeSlots_CourseDaysAreBusyForOtherServices()
    {
        await using var db = await CreateDbWithCourseAsync();
        await AddCourseDateAsync(db, days: 2);
        var availability = new AvailabilityService(db);

        foreach (var day in new[] { Monday, Monday.AddDays(1) })
        {
            var free = (await availability.GetFreeSlotsAsync(DameklippId, IngridId, day))!;
            Assert.DoesNotContain(SlotCalculatorAt(day, 10), free);
            Assert.DoesNotContain(SlotCalculatorAt(day, 11), free);
            Assert.Contains(SlotCalculatorAt(day, 13), free);
        }
    }

    // check if a date with participants cannot be deleted, an empty one can
    [Fact]
    public async Task DeleteAsync_OnlyWithoutParticipants()
    {
        await using var db = await CreateDbWithCourseAsync();
        var date = await AddCourseDateAsync(db);
        var courses = new CourseService(db);
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        await bookings.CreateAsync(Place(date, 1));

        Assert.Equal(DeleteCourseDateOutcome.HasParticipants, await courses.DeleteAsync(KlippOgStil, date.Id));

        var booking = await db.Bookings.SingleAsync();
        booking.Status = besti2.Domain.Enums.BookingStatus.Avlyst;
        await db.SaveChangesAsync();

        Assert.Equal(DeleteCourseDateOutcome.Deleted, await courses.DeleteAsync(KlippOgStil, date.Id));
        Assert.Empty(db.CourseDates);
    }

    // check if a course date cannot be put on top of the teacher's customers
    [Fact]
    public async Task CreateCourseDate_OnTopOfAVisit_IsRefused()
    {
        await using var db = await CreateDbWithCourseAsync();
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        Assert.Equal(CreateBookingOutcome.Created, (await bookings.CreateAsync(new CreateBookingRequest(DameklippId,
            IngridId, SlotCalculatorAt(Monday, 11), "Kari", "+4790000000", "kari@test.example", false))).Outcome);

        var result = await new CourseService(db).CreateAsync(KlippOgStil, HerreklippId,
            new CreateCourseDateRequest(IngridId, Monday, new TimeOnly(10, 0), new TimeOnly(12, 0)));

        Assert.NotNull(result!.Error);
        Assert.Empty(db.CourseDates);
    }

    // check if a kurs cannot also be "Vi kommer til deg", and places must be 1-50
    [Theory]
    [InlineData(8, true)]
    [InlineData(0, false)]
    [InlineData(51, false)]
    public async Task UpdateService_ChecksPlaces(int places, bool atCustomer)
    {
        await using var db = await CreateDbWithCourseAsync();
        var businesses = new BusinessService(db, new FakeGeocodingService(), new FakeImageStorage());

        var error = await businesses.UpdateServiceAsync(KlippOgStil, DameklippId,
            new CreateServiceRequest("Dameklipp", null, 60, 690m, "FastPris", atCustomer, places));

        Assert.NotNull(error);
    }

    private static DateTime SlotCalculatorAt(DateOnly day, int hour) =>
        SlotCalculator.ToUtc(day, new TimeOnly(hour, 0));
}
