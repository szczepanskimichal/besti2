namespace besti2.Application.Businesses;

public record BusinessDetailsDto(
    Guid Id,
    string Slug, // the page address: bestiapp.no/{Slug}
    string Name,
    string Category,
    string? Description,
    string? Email,
    string PhoneNumber,
    string Address,
    string PostalCode,
    string City,
    IReadOnlyList<ServiceDto> Services,
    IReadOnlyList<EmployeeDto> Employees,
    IReadOnlyList<OpeningHoursDto> OpeningHours,
    double? Latitude,
    double? Longitude,
    string? LogoUrl,
    IReadOnlyList<GalleryImageDto> Gallery,
    // Only true in the owner's panel: the business is waiting for approval and customers cannot see it
    bool IsHidden,
    // Free cancellation until X hours before the visit; 0 = any time
    int FreeCancelHours,
    // The business's own website (null = none)
    string? Website,
    // New online bookings are confirmed at once (the confirmation page says so)
    bool AutoConfirm,
    // "Verifisert bedrift": when Brønnøysund last said the business is active; null = no badge
    DateTime? VerifiedUtc = null,
    // "Stempelkort": every N-th visit gives the reward; null = no stamp card
    int? LoyaltyVisits = null,
    string? LoyaltyReward = null,
    // Only in the owner's panel: BESTI has closed the page, and why
    string? SuspendedReason = null,
    // When the business went live on BESTI (approved, or registered for older ones); "Ny på Besti" the first week
    DateTime? JoinedUtc = null,
    // BESTI's example page: the page shows a banner and booking is turned off
    bool IsDemo = false,
    // Only in the owner's panel: the Google review link the customers get after a visit
    string? GoogleReviewUrl = null,
    // "Velg bakgrunn for siden": Rosa, Is, Gronn … (null = BESTI Classic)
    string? PageTheme = null
);