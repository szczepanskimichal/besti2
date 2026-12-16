namespace besti2.Application.Loyalty;

// "Tips en venn": a customer shares a business with a friend; after the friend's first visit both get one
// extra stamp on that business's stamp card
public static class FriendTipRules
{
    // A customer can bring at most this many friends per calendar month (Oslo), so it stays a tip, not a trade
    public const int MaxPerMonth = 5;
}

// What the friend sees on the business page: only the first name of the person who sent the link
public record FriendTipInviteDto(string FirstName);

public interface IFriendTipService
{
    // null = unknown code, the business has no stamp card, or the code's owner has never visited it
    Task<FriendTipInviteDto?> GetInviteAsync(string code, Guid businessId, DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
