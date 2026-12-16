namespace besti2.Application.Bookings;

// "Bekreft at du kommer": the reminder the day before asks the customer to tap "Ja, jeg kommer".
// The business sees who has answered. Nothing is ever cancelled by itself: an unanswered visit only gets a mark,
// and the business decides (call the customer, or cancel so the people on the venteliste hear about the time)
public static class Attendance
{
    // The customer said yes
    public const string Coming = "Kommer";

    // The question went out with the reminder, no answer yet
    public const string Asked = "Spurt";

    // null = not asked (no reminder: booked late, no e-mail, reminders off, or not yet the day before)
    public static string? Of(string? tokenHash, DateTime? confirmedUtc) =>
        confirmedUtc is not null ? Coming : tokenHash is not null ? Asked : null;
}

// The visit behind the link in the e-mail (no login): only what the customer needs to recognise it
public record AttendanceDto(
    string BusinessName,
    string ServiceName,
    string EmployeeName,
    DateTime StartUtc,
    string BusinessPhone,
    bool Confirmed);

public record AttendanceRequest(string Token);

public enum AttendanceOutcome
{
    Confirmed,
    TooLate,
    NotFound
}

public interface IAttendanceService
{
    Task<AttendanceDto?> GetAsync(string token, DateTime nowUtc, CancellationToken cancellationToken = default);

    // "Ja, jeg kommer" from the link in the e-mail
    Task<AttendanceOutcome> ConfirmAsync(string token, DateTime nowUtc, CancellationToken cancellationToken = default);

    // The same from Min BESTI (logged in)
    Task<AttendanceOutcome> ConfirmMineAsync(Guid bookingId, string customerUserId, DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
