using besti2.Application.Admin;

namespace besti2.Endpoints;

// /overta-bedrift on the web: the owner opens the link from BESTI, sees the page that was set up
// and takes it over with a password
public static class OwnerInviteEndpoints
{
    public static void MapOwnerInviteEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/owner-invites");

        group.MapGet("/{token}", async (string token, IBusinessSetupService setupService,
            CancellationToken cancellationToken) =>
        {
            var invite = await setupService.GetInviteAsync(token, DateTime.UtcNow, cancellationToken);
            return invite is null ? Results.NotFound() : Results.Ok(invite);
        }).RequireRateLimiting("search");

        group.MapPost("/{token}/take-over", async (string token, TakeOverRequest request,
            IBusinessSetupService setupService, CancellationToken cancellationToken) =>
        {
            var error = await setupService.TakeOverAsync(token, request, DateTime.UtcNow, cancellationToken);
            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        }).RequireRateLimiting("signup");
    }
}
