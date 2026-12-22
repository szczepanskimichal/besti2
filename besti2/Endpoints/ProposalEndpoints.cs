using besti2.Application.Proposals;

namespace besti2.Endpoints;

public static class ProposalEndpoints
{
    public static void MapProposalEndpoints(this WebApplication app)
    {
        // "Få et forslag gratis" on /for-bedrifter and /registrer-bedrift: no login, so the same per-visitor
        // limit as the sign-up, a hidden field for robots and a daily cap in the service
        app.MapPost("/api/forslag", async (ProposalRequestDto request, IProposalService proposals,
            CancellationToken cancellationToken) =>
        {
            var error = await proposals.SendAsync(request, DateTime.UtcNow, cancellationToken);
            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        }).RequireRateLimiting("signup");
    }
}
