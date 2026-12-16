using besti2.Application.Loyalty;
using besti2.Application.Businesses;

namespace besti2.Endpoints;

public static class GodkjennEndpoints
{
    public static void MapGodkjennEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/godkjenn");

        // BESTI approves a new business: the link in the mail to AdminEmail opens a page that shows it first
        group.MapGet("", async (string token, IBusinessRegistrationService registrationService,
            CancellationToken cancellationToken) =>
        {
            var approval = await registrationService.GetApprovalAsync(token, cancellationToken);
            return approval is null ? Results.NotFound() : Results.Ok(approval);
        }).RequireRateLimiting("signup");

        group.MapPost("", async (ApproveBusinessRequest request, IBusinessRegistrationService registrationService,
                CancellationToken cancellationToken) =>
            await registrationService.ApproveAsync(request.Token, cancellationToken)
                ? Results.NoContent()
                : Results.NotFound()).RequireRateLimiting("signup");

        // "Anbefalt av …" on /for-bedrifter?verv=CODE (only the public name of an open business)
        app.MapGet("/api/anbefal/{code}", async (string code, IReferralService referrals,
            CancellationToken cancellationToken) =>
        {
            var referrer = await referrals.GetReferrerAsync(code, cancellationToken);
            return referrer is null ? Results.NotFound() : Results.Ok(referrer);
        }).RequireRateLimiting("search");

        // "Tips en venn": the first name of the customer who shared the business page with a friend
        app.MapGet("/api/tips/{code}", async (string code, Guid business, IFriendTipService tips,
            CancellationToken cancellationToken) =>
        {
            var invite = await tips.GetInviteAsync(code, business, DateTime.UtcNow, cancellationToken);
            return invite is null ? Results.NotFound() : Results.Ok(invite);
        }).RequireRateLimiting("search");

        group.MapPost("/avvis", async (ApproveBusinessRequest request, IBusinessRegistrationService registrationService,
                CancellationToken cancellationToken) =>
            await registrationService.RejectAsync(request.Token, cancellationToken)
                ? Results.NoContent()
                : Results.NotFound()).RequireRateLimiting("signup");
    }
}