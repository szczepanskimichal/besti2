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

    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
}