using System.Security.Claims;
using besti2.Application.Reports;
using besti2.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace besti2.Endpoints.Panel;

public static class PanelReportEndpoints
{
    // "Rapporter" from the panel: a review of this business, or a message a customer wrote on a visit
    public static void MapPanelReportEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/rapporter", async (ReportRequest request, PanelBusiness business, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IReportService reports, CancellationToken cancellationToken) =>
        {
            var user = await userManager.GetUserAsync(principal);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var error = await reports.ReportAsync(user.Id, user.Email ?? "", business.Id, request, DateTime.UtcNow,
                cancellationToken);
            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        }).RequireRateLimiting("chat");
    }
}
