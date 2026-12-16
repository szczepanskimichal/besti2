using besti2.Application.Customers;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Flytt til BESTI på én kveld": coming visits come with the customer list, matched to services and employees
public class ImportAppointmentTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Herreklipp = new("a1111111-0000-0000-0000-000000000002");
    private static readonly Guid Ingrid = new("b1111111-0000-0000-0000-000000000001");
    private static readonly Guid Sofie = new("b1111111-0000-0000-0000-000000000002");

    // A day well ahead, as the old system writes it
    private static readonly DateOnly Day = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));
    private static string D => Day.ToString("dd.MM.yyyy");

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static (CustomerImportService Import, FakeEmailService Mail) Create(AppDbContext db)
    {
        var mail = new FakeEmailService();
        return (new CustomerImportService(db,
            new BookingService(db, mail, NullLogger<BookingService>.Instance)), mail);
    }

    private static CustomerImportRow Row(int line, string name, string phone, string? date, string? time,
        string? service, string? employee, string? email = null) =>
        new(line, name, phone, email, null, date, time, service, employee);

    // check if coming visits land in the calendar as confirmed, linked by phone, and nobody gets an e-mail
    [Fact]
    public async Task Import_AddsComingVisitsWithoutEmails()
    {
        await using var db = await CreateSeededDbAsync();
        var (import, mail) = Create(db);
        var rows = new[]
        {
            Row(2, "Kari Nordmann", "912 34 567", $"{D} 10:30", null, "herreklipp ", "Ingrid Hansen", "kari@test.example"),
            Row(3, "Ola Nordmann", "+47 913 45 678", D, "kl. 12.00", "Herreklipp", "sofie"),
            Row(4, "Gammel Kunde", "914 56 789", "01.01.2020", "10:00", "Herreklipp", "Ingrid"),
        };

        var (check, _) = await import.ImportAsync(KlippOgStil, new CustomerImportRequest(rows, false, false));
        var (result, error) = await import.ImportAsync(KlippOgStil, new CustomerImportRequest(rows, true, true));

        Assert.Null(error);
        Assert.Equal(2, check!.Appointments);
        Assert.Equal(1, check.PastAppointments);
        Assert.Equal(0, await db.Bookings.CountAsync(b => b.CustomerName == "Kari Nordmann" && !result!.Saved));
        Assert.Equal(2, result!.Appointments);
        var visits = await db.Bookings.Where(b => b.CustomerName != null && b.StartUtc > DateTime.UtcNow
                                                  && (b.CustomerName == "Kari Nordmann" || b.CustomerName == "Ola Nordmann"))
            .OrderBy(b => b.StartUtc).ToListAsync();
        Assert.Equal(2, visits.Count);
        Assert.Equal(Ingrid, visits[0].EmployeeId);
        Assert.Equal(Sofie, visits[1].EmployeeId);
        Assert.All(visits, v => Assert.Equal(Herreklipp, v.ServiceId));
        Assert.All(visits, v => Assert.Equal(Domain.Enums.BookingStatus.Bekreftet, v.Status));
        Assert.All(visits, v => Assert.True(v.NoReminder));
        Assert.Equal(30, (visits[0].EndUtc - visits[0].StartUtc).TotalMinutes);
        Assert.Empty(mail.Sent);
        Assert.Equal(3, await db.ImportedCustomers.CountAsync(c => c.BusinessId == KlippOgStil));
    }

    // check if names the business uses differently are listed, and the business's own match is used
    [Fact]
    public async Task UnknownNames_AreListedUntilMatched()
    {
        await using var db = await CreateSeededDbAsync();
        var (import, _) = Create(db);
        var rows = new[] { Row(2, "Kari Nordmann", "912 34 567", D, "10:00", "Klipp kort hår", "") };

        var (first, _) = await import.ImportAsync(KlippOgStil, new CustomerImportRequest(rows, false, false));
        var (matched, _) = await import.ImportAsync(KlippOgStil, new CustomerImportRequest(rows, true, true,
            new Dictionary<string, Guid> { ["klipp kort hår"] = Herreklipp },
            new Dictionary<string, Guid> { [""] = Sofie }));

        Assert.Equal(["klipp kort hår"], first!.UnknownServices);
        Assert.Equal([""], first.UnknownEmployees);
        Assert.Equal(0, first.Appointments);
        Assert.Equal(1, matched!.Appointments);
        Assert.Equal(Sofie, (await db.Bookings.SingleAsync(b => b.CustomerName == "Kari Nordmann")).EmployeeId);
    }

    // check if the same file imported twice does not double the visits, and a clash in the file is caught
    [Fact]
    public async Task SameFileTwice_DoesNotDoubleVisits()
    {
        await using var db = await CreateSeededDbAsync();
        var (import, _) = Create(db);
        var rows = new[]
        {
            Row(2, "Kari Nordmann", "912 34 567", D, "10:00", "Herreklipp", "Ingrid"),
            Row(3, "Ola Nordmann", "913 45 678", D, "10:15", "Herreklipp", "Ingrid"),
        };

        var (once, _) = await import.ImportAsync(KlippOgStil, new CustomerImportRequest(rows, true, true));
        var (twice, _) = await import.ImportAsync(KlippOgStil, new CustomerImportRequest(rows, true, true));

        // Ola overlaps Kari with the same employee: a real collision, reported with who and when
        Assert.Equal(1, once!.Appointments);
        Assert.Equal(0, once.AppointmentsTaken);
        Assert.Contains(once.Problems, p => p.Line == 3 && p.Message.Contains("Kari Nordmann") && p.Message.Contains("kl. 10:00"));
        // the second run finds Kari's own visit already there and does not add it again
        Assert.Equal(0, twice!.Appointments);
        Assert.Equal(1, twice.AppointmentsTaken);
        Assert.Equal(1, await db.Bookings.CountAsync(b => b.CustomerName == "Kari Nordmann"));
        Assert.Equal(0, await db.Bookings.CountAsync(b => b.CustomerName == "Ola Nordmann"));
    }

    // check if dates and times are read the way Norwegian systems and Excel write them
    [Theory]
    [InlineData("17.12.2030", "10:30", 2030, 12, 17, 10, 30)]
    [InlineData("2030-12-17", "9", 2030, 12, 17, 9, 0)]
    [InlineData("17/12/2030 14.15", "", 2030, 12, 17, 14, 15)]
    [InlineData("2030-12-17T08:05:00", null, 2030, 12, 17, 8, 5)]
    [InlineData("17.12.30", "kl. 1030", 2030, 12, 17, 10, 30)]
    public void Parse_ReadsCommonFormats(string date, string? time, int y, int mo, int d, int h, int mi)
    {
        var parsed = ImportedAppointment.Parse(date, time, out var error);

        Assert.Null(error);
        Assert.Equal((new DateOnly(y, mo, d), new TimeOnly(h, mi)), parsed);
    }

    // check if a date BESTI cannot read is a clear problem, and an empty row is no visit at all
    [Fact]
    public void Parse_BadDate_GivesProblem()
    {
        Assert.Null(ImportedAppointment.Parse("i morgen", "10:00", out var error));
        Assert.Contains("Forstår ikke datoen", error);
        Assert.Null(ImportedAppointment.Parse("", " ", out var none));
        Assert.Null(none);
    }
}
