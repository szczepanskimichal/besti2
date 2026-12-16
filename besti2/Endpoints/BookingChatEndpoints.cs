using System.Security.Claims;
using besti2.Application.BookingChat;
using besti2.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace besti2.Endpoints;

// "Meldinger" on a visit, the customer's side (Min BESTI). The business's side is under /api/panel
public static class BookingChatEndpoints
{
    public static void MapBookingChatEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/me").RequireAuthorization();

        group.MapGet("/bookings/{id:guid}/messages", async (Guid id, ClaimsPrincipal principal,
            UserManager<AppUser> userManager, IBookingChatService chat, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            var result = userId is null ? null : await chat.GetForCustomerAsync(userId, id, cancellationToken);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        // Form fields: text (may be empty with a photo) and file (optional: PNG, JPG or WebP, max 10 MB)
        group.MapPost("/bookings/{id:guid}/messages", async (Guid id, [FromForm] string? text, IFormFile? file,
            ClaimsPrincipal principal, UserManager<AppUser> userManager, IBookingChatService chat,
            CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            if (userId is null)
            {
                return Results.Unauthorized();
            }

            await using var photo = file?.OpenReadStream();
            return ToResult(await chat.SendAsCustomerAsync(userId, id, text, photo, file?.Length ?? 0,
                cancellationToken));
        }).DisableAntiforgery().RequireRateLimiting("chat");

        // The badge on each visit card: unread messages from the business
        group.MapGet("/messages/unread", async (ClaimsPrincipal principal, UserManager<AppUser> userManager,
            IBookingChatService chat, CancellationToken cancellationToken) =>
        {
            var userId = userManager.GetUserId(principal);
            return userId is null
                ? Results.Unauthorized()
                : Results.Ok(await chat.GetUnreadForCustomerAsync(userId, cancellationToken));
        });
    }

    public static IResult ToResult(SendMessageResult result) => result.Outcome switch
    {
        SendMessageOutcome.Sent => Results.NoContent(),
        SendMessageOutcome.NotFound => Results.NotFound(),
        SendMessageOutcome.Closed => Results.Conflict(new { message = result.Error }),
        _ => Results.BadRequest(new { message = result.Error })
    };
}
