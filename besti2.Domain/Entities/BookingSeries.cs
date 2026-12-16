namespace besti2.Domain.Entities;

// "Fast time": the same service, employee, weekday and time every few weeks. The business makes it from one
// booking; the visits are ordinary bookings that point here, so each one can be moved or cancelled on its own
public class BookingSeries
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    // Every 2 to 8 weeks
    public int WeeksBetween { get; set; }
    public DateTime CreatedUtc { get; set; }
}
