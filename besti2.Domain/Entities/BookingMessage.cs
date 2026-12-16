namespace besti2.Domain.Entities;

// "Meldinger" on a visit: the customer and the business write to each other about one booking
// ("Jeg er 10 min forsinket", an inspiration photo). Open from the booking until 7 days after the visit,
// then read-only. Deleted with the booking's personal data (3 years) or when the customer deletes the account
public class BookingMessage
{
    public Guid Id { get; set; }

    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    // true = written by the business (owner panel), false = by the customer
    public bool FromBusiness { get; set; }

    // May be empty when the message is only a photo
    public string Text { get; set; } = "";

    // One inspiration photo (WebP in the image storage), or null
    public string? PhotoFileName { get; set; }

    public DateTime CreatedUtc { get; set; }

    // When the other side opened the chat after this message; null = not read yet
    public DateTime? ReadUtc { get; set; }

    // When an e-mail went out because nobody read it in time (once per message)
    public DateTime? EmailedUtc { get; set; }
}
