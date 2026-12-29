namespace besti2.Application.Businesses;

public record CreateServiceRequest(
    string Name,
    string? Description,
    int DurationMinutes,
    decimal? PriceNok,
    string PriceType,
    bool AtCustomer = false, // "Vi kommer til deg"
    int MaxParticipants = 1, // kurs or group class (1 = a normal visit)
    string? Category = null // the firm's own heading, e.g. Vipper
);