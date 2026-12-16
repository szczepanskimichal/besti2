namespace besti2.Application.Businesses;

// "Anbefal BESTI til en kollega": a business shares its link, a colleague signs up with it, and when payment
// starts the first business gets one free month per counted referral. No amounts in kroner anywhere
public static class ReferralRules
{
    // The most free months one business can get from referrals
    public const int MaxFreeMonths = 12;
}

// The panel card. Counted = approved and has had a first completed visit; Waiting = signed up with the link but
// not there yet
public record ReferralDto(string Code, int Counted, int Waiting, int FreeMonths);

// The public line on /for-bedrifter?verv=CODE: which colleague recommended BESTI
public record ReferrerDto(string BusinessName);

public interface IReferralService
{
    // Makes the code the first time; null = the business does not exist
    Task<ReferralDto?> GetMineAsync(Guid businessId, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Hidden, suspended and demo businesses are not shown as referrers
    Task<ReferrerDto?> GetReferrerAsync(string? code, CancellationToken cancellationToken = default);
}
