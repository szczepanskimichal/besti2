namespace besti2.Application.Bookings;

// "Fast time": the same service, employee, weekday and time every few weeks, at most half a year ahead
public static class BookingSeriesRules
{
    public const int MinWeeks = 2;
    public const int MaxWeeks = 8;
    public const int MonthsAhead = 6;
}

public record MakeSeriesRequest(int Weeks);

// Created = the new visits; Conflicts = the times that were taken or blocked, for the business to fix by hand
public record SeriesResultDto(IReadOnlyList<DateTime> Created, IReadOnlyList<DateTime> Conflicts);

// The customer cancelled the coming visits of a series: TooLate = visits inside the free-cancel deadline
// that are still booked (only by phone)
public record SeriesCancelDto(int Cancelled, IReadOnlyList<DateTime> TooLate);

public interface IBookingSeriesService
{
    // null result + error: not possible (e.g. already a fixed time); otherwise what was made
    Task<(SeriesResultDto? Result, string? Error)> MakeAsync(Guid businessId, Guid bookingId, int weeks,
        DateTime nowUtc, CancellationToken cancellationToken = default);

    // "Avslutt fast time" in the panel: cancels the coming visits after this one; returns how many
    Task<int?> StopAsync(Guid businessId, Guid bookingId, DateTime nowUtc, CancellationToken cancellationToken = default);

    // "Avbestill alle kommende" in Min BESTI; null = not the customer's series
    Task<SeriesCancelDto?> CancelByCustomerAsync(string customerUserId, Guid bookingId, DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
