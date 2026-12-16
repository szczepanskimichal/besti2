namespace besti2.Application.Offers;

// "Tilbud" in the panel: the business writes an offer and BESTI e-mails it to the customers who said yes,
// each with its own "Meld meg av" link
public interface IOfferService
{
    Task<OfferPanelDto> GetPanelAsync(Guid businessId, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task<SendOfferResult> SendAsync(Guid businessId, SendOfferRequest request, DateTime nowUtc,
        CancellationToken cancellationToken = default);
}

public record SendOfferRequest(string? Title, string? Text, DateOnly? ValidUntil);

// Sent = how many got it, otherwise Error
public record SendOfferResult(int? Sent, string? Error);

public record OfferPanelDto(
    int Subscribers,
    int SentThisMonth,
    int MaxPerMonth,
    bool CanSend,
    // Why the button is off (hidden page, no customers yet, the limit), null when it can be sent
    string? Blocked,
    IReadOnlyList<OfferSentDto> History);

public record OfferSentDto(Guid Id, string Title, string Text, DateOnly? ValidUntil, DateTime CreatedUtc,
    int Recipients);

public static class OfferRules
{
    // The promise in the box at booking: "Høyst to i måneden"
    public const int MaxPerMonth = 2;
    public const int TitleMax = 80;
    public const int TextMax = 1000;

    // An offer can run at most this long ahead
    public const int MaxDaysValid = 90;
}
