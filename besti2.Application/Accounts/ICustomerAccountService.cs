namespace besti2.Application.Accounts;

public interface ICustomerAccountService
{
    // forBooking: signed up under a chosen time, so the mail says the time is booked when the link is clicked
    Task<string?> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default,
        bool forBooking = false);

    // Confirms the email with the code from the mail; returns false when the link is wrong or expired
    Task<bool> ConfirmEmailAsync(ConfirmEmailRequest request);

    // /admin support: a new confirmation link to a customer who never got (or lost) the first one.
    // null = sent, otherwise why not
    Task<string?> ResendConfirmationAsync(string userId, CancellationToken cancellationToken = default);
}