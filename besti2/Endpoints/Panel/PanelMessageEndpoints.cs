using besti2.Application.BookingChat;
using Microsoft.AspNetCore.Mvc;

namespace besti2.Endpoints.Panel;

// "Meldinger" on a visit, the business's side
public static class PanelMessageEndpoints
{
    public static void MapPanelMessageEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/bookings/{id:guid}/messages", async (Guid id, PanelBusiness business,
            IBookingChatService chat, CancellationToken cancellationToken) =>
        {
            var result = await chat.GetForBusinessAsync(business.Id, id, cancellationToken);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        group.MapPost("/bookings/{id:guid}/messages", async (Guid id, [FromForm] string? text, IFormFile? file,
            PanelBusiness business, IBookingChatService chat, CancellationToken cancellationToken) =>
        {
            await using var photo = file?.OpenReadStream();
            return BookingChatEndpoints.ToResult(await chat.SendAsBusinessAsync(business.Id, id, text, photo,
                file?.Length ?? 0, cancellationToken));
        }).DisableAntiforgery().RequireRateLimiting("chat");

        group.MapGet("/messages/unread", async (PanelBusiness business, IBookingChatService chat,
                CancellationToken cancellationToken) =>
            Results.Ok(await chat.GetUnreadForBusinessAsync(business.Id, cancellationToken)));
    }
}
