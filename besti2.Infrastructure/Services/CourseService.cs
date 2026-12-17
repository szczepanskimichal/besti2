using besti2.Application.Bookings;
using besti2.Application.Courses;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// Kurs and group classes: the business adds course dates, customers book a place until the date is full
public class CourseService(AppDbContext dbContext) : ICourseService
{
    // The booking page shows the dates of the next year at most
    private const int DaysAhead = 366;

    public async Task<IReadOnlyList<CourseDateDto>?> GetComingAsync(Guid serviceId,
        CancellationToken cancellationToken = default)
    {
        var service = await dbContext.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && !s.IsDeleted && !s.Business.IsHidden, cancellationToken);
        if (service is null || service.MaxParticipants <= 1)
        {
            return null;
        }

        // Like the free times: nothing that starts within the next hour, and nothing too far ahead
        var fromUtc = BookingRules.EarliestStartUtc(DateTime.UtcNow);
        var toUtc = DateTime.UtcNow.AddDays(DaysAhead);
        var dates = await dbContext.CourseDates.AsNoTracking()
            .Where(c => c.ServiceId == serviceId && !c.Employee.IsDeleted && c.StartUtc >= fromUtc &&
                        c.StartUtc < toUtc)
            .OrderBy(c => c.StartUtc)
            .Select(c => new
            {
                c.Id, c.StartUtc, c.EndUtc, c.Days, c.EmployeeId,
                EmployeeName = c.Employee.Name + " " + c.Employee.LastName,
                Taken = dbContext.Bookings.Count(b => b.CourseDateId == c.Id && b.Status != BookingStatus.Avlyst)
            })
            .ToListAsync(cancellationToken);

        return dates.Select(c => new CourseDateDto(c.Id, c.StartUtc, c.EndUtc, c.Days, c.EmployeeId, c.EmployeeName,
                service.MaxParticipants, Math.Max(service.MaxParticipants - c.Taken, 0)))
            .ToList();
    }

    public async Task<IReadOnlyList<PanelCourseDateDto>?> GetForPanelAsync(Guid businessId, Guid serviceId,
        CancellationToken cancellationToken = default)
    {
        var service = await dbContext.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.BusinessId == businessId && !s.IsDeleted,
                cancellationToken);
        if (service is null)
        {
            return null;
        }

        // From yesterday: the business still sees who came to the course that just ended
        var fromUtc = DateTime.UtcNow.AddDays(-1);
        var dates = await dbContext.CourseDates.AsNoTracking()
            .Where(c => c.ServiceId == serviceId && c.EndUtc > fromUtc)
            .OrderBy(c => c.StartUtc)
            .Select(c => new { c.Id, c.StartUtc, c.EndUtc, c.Days, c.EmployeeId, c.Employee.Name, c.Employee.LastName })
            .ToListAsync(cancellationToken);
        var ids = dates.Select(c => c.Id).ToList();
        var participants = await dbContext.Bookings.AsNoTracking()
            .Where(b => b.CourseDateId != null && ids.Contains(b.CourseDateId.Value) && b.Status != BookingStatus.Avlyst)
            .OrderBy(b => b.CreatedUtc)
            .Select(b => new
            {
                CourseDateId = b.CourseDateId!.Value,
                Dto = new CourseParticipantDto(b.Id, b.CustomerName, b.CustomerPhone, b.CustomerEmail,
                    b.Status.ToString(), b.CustomerNote)
            })
            .ToListAsync(cancellationToken);

        return dates.Select(c => new PanelCourseDateDto(c.Id, c.StartUtc, c.EndUtc, c.Days, c.EmployeeId,
                $"{c.Name} {c.LastName}", service.MaxParticipants,
                participants.Where(p => p.CourseDateId == c.Id).Select(p => p.Dto).ToList()))
            .ToList();
    }

    public async Task<CreateCourseDateResult?> CreateAsync(Guid businessId, Guid serviceId,
        CreateCourseDateRequest request, CancellationToken cancellationToken = default)
    {
        var service = await dbContext.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.BusinessId == businessId && !s.IsDeleted,
                cancellationToken);
        var employee = await dbContext.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.EmployeeId && e.BusinessId == businessId && !e.IsDeleted,
                cancellationToken);
        if (service is null || employee is null)
        {
            return null;
        }

        if (service.MaxParticipants <= 1)
        {
            return Error("Sett «Maks deltakere» til mer enn 1 for å legge inn kursdatoer.");
        }

        if (request.Days < 1 || request.Days > BookingRules.MaxCourseDays)
        {
            return Error($"Et kurs kan vare fra 1 til {BookingRules.MaxCourseDays} dager på rad.");
        }

        if (request.Date.Year is < 2000 or > 2100)
        {
            return Error("Ugyldig dato.");
        }

        if (request.ToTime <= request.FromTime)
        {
            return Error("Slutt må være etter start.");
        }

        var startUtc = SlotCalculator.ToUtc(request.Date, request.FromTime);
        var endUtc = SlotCalculator.ToUtc(request.Date.AddDays(request.Days - 1), request.ToTime);
        if (startUtc <= DateTime.UtcNow)
        {
            return Error("Velg en dato fram i tid.");
        }

        if (startUtc > DateTime.UtcNow.AddDays(DaysAhead))
        {
            return Error("Kursdatoer kan legges inn maks ett år fram.");
        }

        // The employee cannot hold the course and take other customers or another course at the same time
        var stretches = CourseRules.DayStretches(startUtc, endUtc, request.Days);
        foreach (var (dayStart, dayEnd) in stretches)
        {
            var busy = await dbContext.Bookings.AnyAsync(b => b.EmployeeId == request.EmployeeId
                                                              && b.CourseDateId == null
                                                              && b.Status != BookingStatus.Avlyst
                                                              && b.StartUtc < dayEnd && b.EndUtc > dayStart,
                cancellationToken);
            if (busy)
            {
                return Error("Den ansatte har allerede kunder da. Velg en annen tid eller flytt timene først.");
            }
        }

        var otherCourses = await dbContext.CourseDates.AsNoTracking()
            .Where(c => c.EmployeeId == request.EmployeeId && c.StartUtc < endUtc && c.EndUtc > startUtc)
            .Select(c => new { c.StartUtc, c.EndUtc, c.Days })
            .ToListAsync(cancellationToken);
        if (otherCourses.Any(c => CourseRules.DayStretches(c.StartUtc, c.EndUtc, c.Days)
                .Any(o => stretches.Any(s => s.StartUtc < o.EndUtc && o.StartUtc < s.EndUtc))))
        {
            return Error("Den ansatte har allerede et kurs da.");
        }

        var courseDate = new CourseDate
        {
            Id = Guid.NewGuid(),
            ServiceId = serviceId,
            EmployeeId = request.EmployeeId,
            StartUtc = startUtc,
            EndUtc = endUtc,
            Days = request.Days,
            CreatedUtc = DateTime.UtcNow
        };
        dbContext.CourseDates.Add(courseDate);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CreateCourseDateResult(new PanelCourseDateDto(courseDate.Id, startUtc, endUtc, request.Days,
            employee.Id, $"{employee.Name} {employee.LastName}", service.MaxParticipants, []));
    }

    public async Task<DeleteCourseDateOutcome> DeleteAsync(Guid businessId, Guid courseDateId,
        CancellationToken cancellationToken = default)
    {
        var courseDate = await dbContext.CourseDates
            .FirstOrDefaultAsync(c => c.Id == courseDateId && c.Service.BusinessId == businessId, cancellationToken);
        if (courseDate is null)
        {
            return DeleteCourseDateOutcome.NotFound;
        }

        // Customers with a place must be told: the business cancels their places first (they get the usual e-mail)
        var hasParticipants = await dbContext.Bookings.AnyAsync(
            b => b.CourseDateId == courseDateId && b.Status != BookingStatus.Avlyst, cancellationToken);
        if (hasParticipants)
        {
            return DeleteCourseDateOutcome.HasParticipants;
        }

        // Cancelled places keep their history, so they let go of the date instead of being deleted
        var cancelled = await dbContext.Bookings.Where(b => b.CourseDateId == courseDateId)
            .ToListAsync(cancellationToken);
        cancelled.ForEach(b => b.CourseDateId = null);
        dbContext.CourseDates.Remove(courseDate);
        await dbContext.SaveChangesAsync(cancellationToken);
        return DeleteCourseDateOutcome.Deleted;
    }

    private static CreateCourseDateResult Error(string message) => new(null, message);
}
