using System.Security.Claims;
using besti2.Application.Feedbacks;
using besti2.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace besti2.Endpoints.Panel;

public static class PanelFeedbackEndpoints
{
    public static void MapPanelFeedbackEndpoints(this RouteGroupBuilder group)
    {
        // "Gi oss tilbakemelding": a form with text, page and an optional screenshot (PNG, JPG or WebP, max 10 MB)
        group.MapPost("/tilbakemelding", async (HttpRequest request, PanelBusiness business, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IFeedbackService feedback, CancellationToken cancellationToken) =>
        {
            if (!request.HasFormContentType)
            {
                return Results.BadRequest(new { message = "Skriv hva du vil si til oss." });
            }

            var form = await request.ReadFormAsync(cancellationToken);
            var user = await userManager.GetUserAsync(principal);
            var file = form.Files.GetFile("file");
            await using var stream = file?.OpenReadStream();
            var error = await feedback.SendAsync(business.Id, user?.Email ?? "", form["text"].ToString(),
                form["page"].ToString(), stream, file?.Length ?? 0, DateTime.UtcNow, cancellationToken);
            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        }).DisableAntiforgery().RequireRateLimiting("upload");
    }
}
