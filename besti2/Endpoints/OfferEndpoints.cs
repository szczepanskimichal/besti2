using System.Security.Claims;
using besti2.Application.Offers;
using besti2.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace besti2.Endpoints;

// "Tilbud": the customer's yes to offers by e-mail from a business, and the "Meld meg av" link in every offer
public static class OfferEndpoints
{
    public static void MapOfferEndpoints(this WebApplication app)
    {
        var mine = app.MapGroup("/api/me/offers").RequireAuthorization();

        mine.MapGet("", async (ClaimsPrincipal principal, UserManager<AppUser> userManager,
                IOfferConsentService offers, CancellationToken cancellationToken) =>
            Results.Ok(await offers.GetMineAsync(userManager.GetUserId(principal)!, cancellationToken)));

        mine.MapGet("/{businessId:guid}", async (Guid businessId, ClaimsPrincipal principal,
                UserManager<AppUser> userManager, IOfferConsentService offers, CancellationToken cancellationToken) =>
            Results.Ok(new
            {
                consent = await offers.HasAsync(userManager.GetUserId(principal)!, businessId, cancellationToken)
            }));

        mine.MapPut("/{businessId:guid}", async (Guid businessId, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IOfferConsentService offers, CancellationToken cancellationToken) =>
        {
            var error = await offers.AddAsync(userManager.GetUserId(principal)!, businessId,
                OfferConsentSources.MinBesti, DateTime.UtcNow, cancellationToken);
            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        });

        mine.MapDelete("/{businessId:guid}", async (Guid businessId, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IOfferConsentService offers, CancellationToken cancellationToken) =>
        {
            await offers.RemoveAsync(userManager.GetUserId(principal)!, businessId, cancellationToken);
            return Results.NoContent();
        });

        // Without logging in: GET only shows the business (mail programs open links on their own), POST says no
        var unsubscribe = app.MapGroup("/api/offers/unsubscribe");

        unsubscribe.MapGet("/{token}", async (string token, IOfferConsentService offers,
            CancellationToken cancellationToken) =>
        {
            var business = await offers.GetByUnsubscribeTokenAsync(token, cancellationToken);
            return business is null ? Results.NotFound() : Results.Ok(new { businessName = business });
        }).RequireRateLimiting("search");

        unsubscribe.MapPost("/{token}", async (string token, IOfferConsentService offers,
                CancellationToken cancellationToken) =>
            await offers.UnsubscribeAsync(token, cancellationToken) ? Results.NoContent() : Results.NotFound())
            .RequireRateLimiting("search");
    }
}
