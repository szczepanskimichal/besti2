namespace besti2.Application.Offers;

// "Tilbud": which businesses a customer wants offers from by e-mail, and the one-click "Meld meg av"
public interface IOfferConsentService
{
    Task<IReadOnlyList<OfferConsentDto>> GetMineAsync(string userId, CancellationToken cancellationToken = default);

    Task<bool> HasAsync(string userId, Guid businessId, CancellationToken cancellationToken = default);

    // Saying yes twice changes nothing. null = saved, otherwise the error
    Task<string?> AddAsync(string userId, Guid businessId, string source, DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(string userId, Guid businessId, CancellationToken cancellationToken = default);

    // The link in an offer e-mail: the business's name, or null when the link is unknown (or already used)
    Task<string?> GetByUnsubscribeTokenAsync(string token, CancellationToken cancellationToken = default);

    // false = unknown link (the customer may already have said no)
    Task<bool> UnsubscribeAsync(string token, CancellationToken cancellationToken = default);
}

public record OfferConsentDto(Guid BusinessId, string BusinessName, string BusinessSlug, string City,
    DateTime CreatedUtc);

public static class OfferConsentSources
{
    public const string Booking = "Bestilling";
    public const string MinBesti = "Min BESTI";
}
