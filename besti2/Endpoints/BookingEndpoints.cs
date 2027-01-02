using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using besti2.Application.Bookings;
using besti2.Application.Courses;
using besti2.Infrastructure.Identity;

namespace besti2.Endpoints;

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api");

        // Get availability for a service and employee on a specific date
        group.MapGet("/availability", async (Guid serviceId, Guid employeeId, DateOnly date,
            IAvailabilityService availability, CancellationToken cancellationToken, int units = 1,
            string? extra = null) =>
        {
            if (ParseExtras(extra) is not { } extras)
            {
                return Results.NotFound();
            }

            var slots = await availability.GetFreeSlotsAsync(serviceId, employeeId, date, units, cancellationToken,
                extras);
            return slots is null ? Results.NotFound() : Results.Ok(slots);
        }).RequireRateLimiting("search");

        // "Velg dag": free times for 7 days from a date (days=42 = the whole month calendar);
        // without employeeId = anyone free; persons=2 = BESTI sammen (two employees free at the same time)
        group.MapGet("/availability/days", async (Guid serviceId, Guid? employeeId, DateOnly from,
            IAvailabilityService availability, CancellationToken cancellationToken, int units = 1, int persons = 1,
            int days = 7, string? extra = null) =>
        {
            // extra = "Legg til en tjeneste til": ids of extra services, comma separated
            if (ParseExtras(extra) is not { } extras)
            {
                return Results.NotFound();
            }

            var freeDays = await availability.GetFreeDaysAsync(serviceId, employeeId, from, days, units, persons,
                cancellationToken, extras);
            return freeDays is null ? Results.NotFound() : Results.Ok(freeDays);
        }).RequireRateLimiting("search");
        // Kurs: the coming course dates with places left (the booking page shows them instead of free times)
        group.MapGet("/services/{serviceId:guid}/course-dates", async (Guid serviceId, ICourseService courses,
            CancellationToken cancellationToken) =>
        {
            var dates = await courses.GetComingAsync(serviceId, cancellationToken);
            return dates is null ? Results.NotFound() : Results.Ok(dates);
        }).RequireRateLimiting("search");

        // Create a new booking (customers only; name and email come from the account)
        group.MapPost("/bookings",
            async (CreateBookingRequest request, ClaimsPrincipal principal, UserManager<AppUser> userManager,
                IBookingService bookingService, CancellationToken cancellationToken) =>
            {
                var user = await userManager.GetUserAsync(principal);
                if (user is null || user.BusinessId is not null)
                {
                    return Results.BadRequest(new { message = "Logg inn med en kundekonto for å bestille." });
                }

                // Never trust name/email from the form: use the account's
                var fromAccount = request with { CustomerName = user.FullName ?? "", CustomerEmail = user.Email ?? "" };
                var result = await bookingService.CreateAsync(fromAccount, user.Id, cancellationToken);
                return result.Outcome switch
                {
                    CreateBookingOutcome.Created => Results.Created($"/api/bookings/{result.Booking!.Id}",
                        result.Booking),
                    CreateBookingOutcome.Invalid => Results.BadRequest(new { message = result.Error }),
                    CreateBookingOutcome.SlotTaken => Results.Conflict(
                        new { message = "Tiden er dessverre ikke lenger ledig." }),
                    CreateBookingOutcome.CustomerBusy => Results.Conflict(
                        new { message = "Du har allerede en time på dette tidspunktet." }),
                    _ => Results.NotFound()
                };
            }).RequireAuthorization().RequireRateLimiting("booking");

        // Customer: own bookings for "Mine bestillinger"
        group.MapGet("/me/bookings", async (ClaimsPrincipal principal, UserManager<AppUser> userManager,
            IBookingService bookingService, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            return userId is null
                ? Results.Unauthorized()
                : Results.Ok(await bookingService.GetForCustomerAsync(userId, cancellationToken));
        }).RequireAuthorization();

        // Customer: cancel own booking before it starts; the body { message } is optional
        group.MapPost("/me/bookings/{id:guid}/avbestill", async (Guid id, CancelBookingRequest? request,
            ClaimsPrincipal principal, UserManager<AppUser> userManager, IBookingService bookingService,
            CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            return await bookingService.CancelByCustomerAsync(id, userId, request?.Message,
                    cancellationToken: cancellationToken) switch
                {
                    UpdateBookingStatusOutcome.Updated => Results.NoContent(),
                    UpdateBookingStatusOutcome.InvalidTransition => Results.BadRequest(
                        new { message = "Bestillingen kan ikke avbestilles lenger." }),
                    UpdateBookingStatusOutcome.TooLate => Results.BadRequest(
                        new { message = "Fristen for gratis avbestilling er ute. Ring bedriften." }),
                    _ => Results.NotFound()
                };
        }).RequireAuthorization();
        // "Fast time": cancel this and all coming visits of the series (each with the normal free-cancel rule)
        group.MapPost("/me/bookings/{id:guid}/avbestill-fast-time", async (Guid id, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IBookingSeriesService series, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            var result = await series.CancelByCustomerAsync(userId, id, DateTime.UtcNow, cancellationToken);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).RequireAuthorization();

        // "Ny tid": the moved visit behind the one-time link in the e-mail (no login, so it works for every customer)
        group.MapGet("/ny-tid",
            async (string? token, IBookingService bookingService, CancellationToken cancellationToken) =>
            {
                var newTime = await bookingService.GetNewTimeAsync(token ?? "", cancellationToken);
                return newTime is null ? Results.NotFound() : Results.Ok(newTime);
            }).RequireRateLimiting("booking");

        // The customer's answer from the link: Godta (the business confirms next) or Passer ikke (cancelled)
        group.MapPost("/ny-tid", async (NewTimeAnswerRequest request, IBookingService bookingService,
                    CancellationToken cancellationToken) =>
                NewTimeResult(
                    await bookingService.AnswerNewTimeAsync(request.Token, request.Accept, cancellationToken)))
            .RequireRateLimiting("booking");

        // The same answer from Min Besti (logged in)
        group.MapPost("/me/bookings/{id:guid}/ny-tid", async (Guid id, NewTimeAnswer request, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IBookingService bookingService, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            return NewTimeResult(
                await bookingService.AnswerNewTimeByCustomerAsync(id, userId, request.Accept, cancellationToken));
        }).RequireAuthorization();
        // "Bekreft at du kommer": the visit behind the one-tap link in the reminder e-mail (no login)
        group.MapGet("/kommer",
            async (string? token, IAttendanceService attendance, CancellationToken cancellationToken) =>
            {
                var visit = await attendance.GetAsync(token ?? "", DateTime.UtcNow, cancellationToken);
                return visit is null ? Results.NotFound() : Results.Ok(visit);
            }).RequireRateLimiting("booking");

        // "Ja, jeg kommer" from the link
        group.MapPost("/kommer", async (AttendanceRequest request, IAttendanceService attendance,
                    CancellationToken cancellationToken) =>
                AttendanceResult(await attendance.ConfirmAsync(request.Token, DateTime.UtcNow, cancellationToken)))
            .RequireRateLimiting("booking");

        // The same from Min BESTI (logged in)
        group.MapPost("/me/bookings/{id:guid}/kommer", async (Guid id, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IAttendanceService attendance, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            return AttendanceResult(
                await attendance.ConfirmMineAsync(id, userId, DateTime.UtcNow, cancellationToken));
        }).RequireAuthorization();
    }

    private static IResult AttendanceResult(AttendanceOutcome outcome) => outcome switch
    {
        AttendanceOutcome.Confirmed => Results.NoContent(),
        AttendanceOutcome.TooLate => Results.BadRequest(new { message = "Timen har allerede startet." }),
        _ => Results.NotFound(new { message = "Lenken er ikke gyldig lenger. Kanskje timen er flyttet eller avlyst?" })
    };

    private static IResult NewTimeResult(NewTimeOutcome outcome) => outcome switch
    {
        NewTimeOutcome.Accepted or NewTimeOutcome.Declined => Results.Ok(new { outcome = outcome.ToString() }),
        NewTimeOutcome.TooLate => Results.BadRequest(new { message = "Timen har allerede startet." }),
        _ => Results.NotFound(new { message = "Lenken er ikke gyldig lenger. Kanskje du allerede har svart?" })
    };

    // "id1,id2" from the address; null = something that is not a list of ids
    private static List<Guid>? ParseExtras(string? extra)
    {
        if (string.IsNullOrWhiteSpace(extra))
        {
            return [];
        }

        var ids = new List<Guid>();
        foreach (var part in extra.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Take(10))
        {
            if (!Guid.TryParse(part, out var id))
            {
                return null;
            }

            ids.Add(id);
        }

        return ids;
    }
}
