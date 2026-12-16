using besti2.Application.Offers;

namespace besti2.Endpoints.Panel;

// "Tilbud": how many customers said yes, what was sent, and "Send tilbud"
public static class PanelOfferEndpoints
{
    public static void MapPanelOfferEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/offers", async (PanelBusiness business, IOfferService offerService,
                CancellationToken cancellationToken) =>
            Results.Ok(await offerService.GetPanelAsync(business.Id, DateTime.UtcNow, cancellationToken)));

        group.MapPost("/offers", async (SendOfferRequest request, PanelBusiness business,
            IOfferService offerService, CancellationToken cancellationToken) =>
        {
            var result = await offerService.SendAsync(business.Id, request, DateTime.UtcNow, cancellationToken);
            return result.Sent is int sent ? Results.Ok(new { sent }) : Results.BadRequest(new { message = result.Error });
        });
    }
}
