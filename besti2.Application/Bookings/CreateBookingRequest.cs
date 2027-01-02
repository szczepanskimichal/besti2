namespace besti2.Application.Bookings;

public record CreateBookingRequest(
    Guid ServiceId,
    Guid EmployeeId,
    DateTime StartUtc,
    string CustomerName,
    string CustomerPhone,
    string CustomerEmail,
    bool MarketingConsent,
    string? Note = null,
    int Units = 1, // "Per time" services: how many hours in a row
    string? Source = null, // "Hvor kommer kundene fra?" (one of BookingSources)
    string? TipsCode = null, // "Tips en venn": the code from the friend's share link
    string? VisitAddress = null, // where the job is done, for a service "Vi kommer til deg"
    Guid? CourseDateId = null, // kurs: the course date the customer takes a place on
    IReadOnlyList<Guid>? ExtraServiceIds = null // "Legg til en tjeneste til": done right after, same employee
);