using System.Security.Claims;
using besti2.Application.Reports;
using besti2.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace besti2.Endpoints;

// "Rapporter" and "Blokker" for logged-in customers. Businesses report from /api/panel/rapporter
public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/me").RequireAuthorization();

        // A review, a message from the business on my visit, or a line in a BESTI-chat I am in
        group.MapPost("/rapporter", async (ReportRequest request, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IReportService reports, CancellationToken cancellationToken) =>
        {
            var user = await userManager.GetUserAsync(principal);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var error = await reports.ReportAsync(user.Id, user.Email ?? "", null, request, DateTime.UtcNow,
                cancellationToken);
            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        }).RequireRateLimiting("chat");

        // Block the person who wrote this BESTI-chat line
        group.MapPost("/blokker", async (BlockRequest request, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IReportService reports, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            return await reports.BlockAsync(userId, request.MessageId, DateTime.UtcNow, cancellationToken) switch
            {
                BlockOutcome.Done => Results.NoContent(),
                BlockOutcome.Invalid => Results.BadRequest(new { message = "Du kan ikke blokkere denne personen." }),
                _ => Results.NotFound(new { message = "Fant ikke meldingen." })
            };
        }).RequireRateLimiting("chat");

        group.MapDelete("/blokker/{id:guid}", async (Guid id, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IReportService reports, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            return await reports.UnblockAsync(userId, id, cancellationToken) ? Results.NoContent() : Results.NotFound();
        }).RequireRateLimiting("chat");
    }
}
