namespace besti2.Domain.Entities;

// "Tips en venn": a customer shared a business with a friend, and the friend booked through the link.
// When the friend's first visit has taken place, both get one extra stamp on that business's stamp card
// (counted, never stored as a number, like the other stamps; see LoyaltyService)
public class FriendTip
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    // The customer who shared the link, and the friend who booked
    public string ReferrerUserId { get; set; } = null!;
    public string FriendUserId { get; set; } = null!;

    // The friend's first booking; the stamps come when it has taken place (removed with the booking)
    public Guid FriendBookingId { get; set; }
    public Booking FriendBooking { get; set; } = null!;

    public DateTime CreatedUtc { get; set; }
}
