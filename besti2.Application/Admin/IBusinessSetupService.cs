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

    // "Forslag til {Firma}": the secret part of the preview link, made the first time it is asked for.
    // null = not possible (the page is visible, has an owner, is a demo or is closed by BESTI)
    Task<string?> PreviewTokenAsync(Guid businessId, CancellationToken cancellationToken = default);

    // A page BESTI may still fill in itself (logo, photos, description): hidden, no owner, not a demo, not closed.
    // After the take-over only the owner changes these, in the panel
    Task<bool> IsUnclaimedAsync(Guid businessId, CancellationToken cancellationToken = default);

    // "Beskrivelse" on a page nobody owns yet; empty removes it. null = saved, otherwise the error
    Task<string?> SetDescriptionAsync(Guid businessId, string? description,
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
    string? OrgNumber, // optional: a page without it gets no "Verifisert bedrift" badge
    string Category,
    string? Phone, // optional: the owner gives it when taking over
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

public record AdminDescriptionRequest(string? Description);

// What the admin card shows for a page nobody owns yet: the logo, the photos (the first is the cover) and the text
public record AdminBusinessMediaDto(string? LogoUrl, string? Description,
    IReadOnlyList<besti2.Application.Businesses.GalleryImageDto> Gallery);

public record OwnerInviteServiceDto(string Name, int DurationMinutes, decimal? PriceNok, string PriceType);

public record OwnerInviteDto(
    string BusinessName,
    string Address,
    string PostalCode,
    string City,
    string Email,
    IReadOnlyList<OwnerInviteServiceDto> Services,
    bool NeedsPhone = false); // set up without a phone number: the take-over form asks for it

public record TakeOverRequest(string? Password, bool AcceptDataProcessing, string? Phone = null);
