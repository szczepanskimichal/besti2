namespace besti2.Application.Businesses;

public record UpdateProfileRequest(
    string? Description,
    string Phone,
    string Address,
    string PostalCode,
    string City,
    // Public e-mail for customers; empty removes it
    string? ContactEmail = null,
    // Free cancellation until X hours before the visit (0, 2, 12, 24 or 48)
    int FreeCancelHours = 24,
    // The business's own website; empty removes it, "klippogstil.no" becomes https://klippogstil.no
    string? Website = null,
    // New online bookings are confirmed at once
    bool AutoConfirm = false,
    // "Google-vurderingslenke": the business's Google review link; empty removes it
    string? GoogleReviewUrl = null
);
// "Velg bakgrunn for siden": Classic, Rosa, Is, Gronn, Eukalyptus, Salvie, Lin, Fersken or Solv
public record PageThemeRequest(string? Theme);

// Admin: a new page address, e.g. "stenseth-studio"
public record SlugRequest(string? Slug);
