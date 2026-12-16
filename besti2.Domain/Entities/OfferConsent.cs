namespace besti2.Domain.Entities;

// "Tilbud": the customer said yes to offers by e-mail from one business (markedsføringsloven § 15: only with
// the customer's own yes, and a way to say no in every message). One row per customer and business
public class OfferConsent
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }

    // Where the yes was given: "Bestilling" (the box when booking) or "Min BESTI"
    public string Source { get; set; } = null!;

    // The "Meld meg av" link in every offer works without logging in. It can only remove this yes,
    // so it is kept as it is (a hash could not be put in the next e-mail)
    public string UnsubscribeToken { get; set; } = null!;
}
