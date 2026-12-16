namespace besti2.Application.Admin;

// "Vi setter opp alt for deg": BESTI makes the business page from the salon's price list, and the owner
// takes it over with a link (choose a password, accept the agreement) instead of filling everything in
public interface IBusinessSetupService
{
    // A hidden page with the services, the business as its only employee and Mon–Fri 09–17
    Task<AdminSetupResult> CreateAsync(AdminSetupRequest request, CancellationToken cancellationToken = default);

    // Sends the link to the owner (a new one replaces the old link). null = sent, otherwise the error
    Task<string?> InviteOwnerAsync(Guid businessId, string? email, DateTime nowUtc,
        CancellationToken cancellationToken = default);

    // The link from the e-mail; null = unknown, expired or already taken over
    Task<OwnerInviteDto?> GetInviteAsync(string token, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Makes the owner account (the e-mail is confirmed by the link itself) and shows the page to customers.
    // null = taken over, otherwise the error
    Task<string?> TakeOverAsync(string token, TakeOverRequest request, DateTime nowUtc,
        CancellationToken cancellationToken = default);
}

public record AdminSetupRequest(
    string BusinessName,
    string OrgNumber,
    string Category,
    string Phone,
    string Address,
    string PostalCode,
    string City,
    string? ContactEmail,
    string? PriceList,
    string? ReferralSource = null,
    string? ReferralCode = null); // the code of the business that recommended BESTI (optional)

// BusinessId when made, otherwise the error
public record AdminSetupResult(Guid? BusinessId, string? Error);

public record AdminOwnerInviteRequest(string? Email);

public record OwnerInviteServiceDto(string Name, int DurationMinutes, decimal? PriceNok, string PriceType);

public record OwnerInviteDto(
    string BusinessName,
    string Address,
    string PostalCode,
    string City,
    string Email,
    IReadOnlyList<OwnerInviteServiceDto> Services);

public record TakeOverRequest(string? Password, bool AcceptDataProcessing);
