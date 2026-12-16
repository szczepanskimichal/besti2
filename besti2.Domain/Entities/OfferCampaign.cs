namespace besti2.Domain.Entities;

// "Tilbud": one offer the business sent by e-mail to the customers who said yes (OfferConsent).
// Kept so the panel can show what was sent and count the limit per month
public class OfferCampaign
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Text { get; set; } = null!;

    // The last day the offer is valid (Oslo); null = not said
    public DateOnly? ValidUntil { get; set; }

    public DateTime CreatedUtc { get; set; }

    // How many customers got it
    public int Recipients { get; set; }
}
