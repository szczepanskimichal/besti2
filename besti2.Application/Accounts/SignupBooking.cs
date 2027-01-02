namespace besti2.Application.Accounts;

// "Bestill uten å gå ut av siden": a new customer types name, phone, e-mail and password right under the chosen
// time. The account is made and the time is remembered; clicking the link in the mail confirms the e-mail AND
// books the time, so nobody has to find the time again after confirming
public record RegisterAndBookRequest(
    string FullName,
    string Email,
    string Password,
    string Phone,
    string BusinessSlug,
    Guid ServiceId,
    Guid EmployeeId,
    DateTime StartUtc,
    int Units = 1,
    string? Note = null,
    string? Source = null,
    string? TipsCode = null,
    string? VisitAddress = null,
    bool MarketingConsent = false,
    IReadOnlyList<Guid>? ExtraServiceIds = null);

// What happened to the remembered time when the e-mail was confirmed.
// Outcome: Created, SlotTaken, CustomerBusy, Invalid, NotFound or Expired
public record SignupBookingResult(
    string Outcome,
    string BusinessSlug,
    Guid ServiceId,
    Guid EmployeeId,
    DateTime StartUtc,
    string? Message = null,
    IReadOnlyList<Guid>? ExtraServiceIds = null);

public interface ISignupBookingService
{
    // null = account made and time remembered (mail sent), otherwise the message for the form
    Task<string?> RegisterAndHoldAsync(RegisterAndBookRequest request, CancellationToken cancellationToken = default);

    // After the e-mail link: books the remembered time. null = nothing was remembered for this account
    Task<SignupBookingResult?> CompleteAsync(string userId, CancellationToken cancellationToken = default);
}
