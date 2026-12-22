namespace besti2.Application.Businesses;

public record RegisterBusinessRequest(
    string BusinessName,
    string? OrgNumber, // optional: without it, no "Verifisert bedrift" badge
    string Category,
    string Email,
    string Phone,
    string Address,
    string PostalCode,
    string City,
    string Password,
    bool AcceptDataProcessing = false,
    // Public e-mail for customers; empty = only the phone is shown
    string? ContactEmail = null,
    // "Hvor hørte du om BESTI?" (optional, one of ReferralSources.All)
    string? ReferralSource = null,
    // "Anbefal BESTI": the code from the colleague's link /for-bedrifter?verv=CODE (optional)
    string? ReferralCode = null
);