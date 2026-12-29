using besti2.Domain.Enums;

namespace besti2.Domain.Entities;

public class Service
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public decimal? PriceNok { get; set; }
    public PriceType PriceType { get; set; }
    public bool IsDeleted { get; set; }
    // "Vi kommer til deg": the job is done at the customer's place (craftsman, gardener, cleaner), so the customer
    // writes the address when booking
    public bool AtCustomer { get; set; }

    // Kurs or group class: how many customers can book the same course date (1 = a normal visit, one at a time).
    // With more than 1 the customers book on the course dates the business adds (CourseDate), not on free times
    public int MaxParticipants { get; set; } = 1;

    // The firm's own heading for the service (e.g. Vipper, Bryn, Negler); null = shown last, without a heading
    public string? Category { get; set; }

    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
}