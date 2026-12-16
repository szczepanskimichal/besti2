using System.Text.RegularExpressions;
using besti2.Application.Bookings;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using besti2.Infrastructure.Services.Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Bekreft at du kommer": the question goes with the reminder, the yes comes from the link or Min BESTI,
// and the business sees who answered. Nothing is ever cancelled by itself
public class AttendanceTests
{
    private static readonly Guid Herreklipp = new("a1111111-0000-0000-0000-000000000002");

    private static Booking NewBooking(DateTime startUtc, string? userId = "kunde-1") => new()
    {
        Id = Guid.NewGuid(),
        StartUtc = startUtc,
        EndUtc = startUtc.AddMinutes(30),
        CreatedUtc = startUtc.AddDays(-3),
        CustomerName = "Ola",
        CustomerPhone = "+4790000000",
        CustomerEmail = "kunde@test.example",
        CustomerUserId = userId,
        Status = BookingStatus.Bekreftet,
        ServiceId = Herreklipp,
        EmployeeId = new Guid("b1111111-0000-0000-0000-000000000001")
    };

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    // Sends the reminder for one visit and returns the token from the link in the e-mail
    private static async Task<(string Token, FakeEmailService Email)> RemindAsync(AppDbContext db, DateTime nowUtc)
    {
        var email = new FakeEmailService();
        await new BookingReminder(db, email, NullLogger<BookingReminder>.Instance, "https://bestiapp.no")
            .SendRemindersAsync(nowUtc);
        var mail = Assert.Single(email.Sent);
        var match = Regex.Match(mail.Body, @"https://bestiapp\.no/kommer\?token=([A-Za-z0-9_-]+)");
        Assert.True(match.Success, mail.Body);
        return (match.Groups[1].Value, email);
    }

    // check if the reminder asks "Kommer du?" with a one-tap link and in the bell, and keeps only the hash
    [Fact]
    public async Task Reminder_AsksInMailAndBell()
    {
        await using var db = await CreateSeededDbAsync();
        var now = new DateTime(2030, 1, 7, 9, 0, 0, DateTimeKind.Utc);
        db.Bookings.Add(NewBooking(now.AddHours(23)));
        await db.SaveChangesAsync();

        var (token, _) = await RemindAsync(db, now);

        var booking = await db.Bookings.SingleAsync();
        Assert.NotNull(booking.AttendanceTokenHash);
        Assert.NotEqual(token, booking.AttendanceTokenHash);
        Assert.Null(booking.AttendanceConfirmedUtc);
        var bell = Assert.Single(await db.Notifications.ToListAsync());
        Assert.StartsWith("Kommer du? Herreklipp hos Klipp & Stil Frisør i morgen kl. 09:00", bell.Text);
        Assert.Equal($"/min-besti#time-{booking.Id}", bell.Link);
    }

    // check if "Ja, jeg kommer" from the link saves the yes once, takes the question out of the bell and
    // can be tapped again without harm
    [Fact]
    public async Task Confirm_FromLink_SavesYes()
    {
        await using var db = await CreateSeededDbAsync();
        var now = DateTime.UtcNow;
        db.Bookings.Add(NewBooking(now.AddHours(20)));
        await db.SaveChangesAsync();
        var (token, _) = await RemindAsync(db, now);
        var attendance = new AttendanceService(db);

        var before = await attendance.GetAsync(token, now);
        var first = await attendance.ConfirmAsync(token, now.AddMinutes(1));
        var again = await attendance.ConfirmAsync(token, now.AddMinutes(2));
        var after = await attendance.GetAsync(token, now.AddMinutes(3));

        Assert.NotNull(before);
        Assert.False(before.Confirmed);
        Assert.Equal("Klipp & Stil Frisør", before.BusinessName);
        Assert.Equal(AttendanceOutcome.Confirmed, first);
        Assert.Equal(AttendanceOutcome.Confirmed, again);
        Assert.True(after!.Confirmed);
        Assert.Equal(now.AddMinutes(1), (await db.Bookings.SingleAsync()).AttendanceConfirmedUtc);
        Assert.Empty(await db.Notifications.ToListAsync());
    }

    // check if a wrong token, a cancelled visit and a visit that has started cannot be confirmed
    [Fact]
    public async Task Confirm_WrongOrOld_IsRefused()
    {
        await using var db = await CreateSeededDbAsync();
        var now = DateTime.UtcNow;
        db.Bookings.Add(NewBooking(now.AddHours(20)));
        await db.SaveChangesAsync();
        var (token, _) = await RemindAsync(db, now);
        var attendance = new AttendanceService(db);

        Assert.Equal(AttendanceOutcome.NotFound, await attendance.ConfirmAsync("feil-token", now));
        Assert.Equal(AttendanceOutcome.TooLate, await attendance.ConfirmAsync(token, now.AddHours(21)));
        Assert.Null(await attendance.GetAsync(token, now.AddHours(21)));

        (await db.Bookings.SingleAsync()).Status = BookingStatus.Avlyst;
        await db.SaveChangesAsync();
        Assert.Equal(AttendanceOutcome.NotFound, await attendance.ConfirmAsync(token, now));
        Assert.Null(await attendance.GetAsync(token, now));
        Assert.Null((await db.Bookings.SingleAsync()).AttendanceConfirmedUtc);
    }

    // check if Min BESTI confirms only the customer's own visit, and only once the question was asked
    [Fact]
    public async Task ConfirmMine_OnlyOwnAskedVisit()
    {
        await using var db = await CreateSeededDbAsync();
        var now = DateTime.UtcNow;
        var notAsked = NewBooking(now.AddDays(5));
        db.Bookings.Add(NewBooking(now.AddHours(20)));
        await db.SaveChangesAsync();
        await RemindAsync(db, now);
        db.Bookings.Add(notAsked);
        await db.SaveChangesAsync();
        var asked = await db.Bookings.SingleAsync(b => b.Id != notAsked.Id);
        var attendance = new AttendanceService(db);

        Assert.Equal(AttendanceOutcome.NotFound, await attendance.ConfirmMineAsync(asked.Id, "kunde-2", now));
        Assert.Equal(AttendanceOutcome.NotFound, await attendance.ConfirmMineAsync(notAsked.Id, "kunde-1", now));
        Assert.Equal(AttendanceOutcome.Confirmed, await attendance.ConfirmMineAsync(asked.Id, "kunde-1", now));
        Assert.NotNull((await db.Bookings.SingleAsync(b => b.Id == asked.Id)).AttendanceConfirmedUtc);
    }

    // check if the panel shows Spurt with the venteliste count that day, and Kommer after the yes
    [Fact]
    public async Task Panel_ShowsAnswerAndWaitlist()
    {
        await using var db = await CreateSeededDbAsync();
        var now = DateTime.UtcNow;
        var booking = NewBooking(now.AddHours(20));
        db.Bookings.Add(booking);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(booking.StartUtc,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo")));
        db.WaitlistEntries.AddRange(
            new WaitlistEntry { Id = Guid.NewGuid(), UserId = "venter-1", ServiceId = Herreklipp, Date = day, CreatedUtc = now },
            new WaitlistEntry { Id = Guid.NewGuid(), UserId = "venter-2", ServiceId = Herreklipp, Date = day, CreatedUtc = now },
            new WaitlistEntry { Id = Guid.NewGuid(), UserId = "venter-3", ServiceId = Herreklipp, Date = day.AddDays(1), CreatedUtc = now });
        await db.SaveChangesAsync();
        var (token, _) = await RemindAsync(db, now);
        var bookings = new BookingService(db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        var businessId = (await db.Services.SingleAsync(s => s.Id == Herreklipp)).BusinessId;

        var asked = Assert.Single(await bookings.GetForBusinessAsync(businessId));
        await new AttendanceService(db).ConfirmAsync(token, now);
        var coming = Assert.Single(await bookings.GetForBusinessAsync(businessId));
        var mine = Assert.Single(await bookings.GetForCustomerAsync("kunde-1"));

        Assert.Equal(Attendance.Asked, asked.Attendance);
        Assert.Equal(2, asked.WaitlistCount);
        Assert.Equal(Attendance.Coming, coming.Attendance);
        Assert.Equal(0, coming.WaitlistCount);
        Assert.Equal(Attendance.Coming, mine.Attendance);
    }
}
