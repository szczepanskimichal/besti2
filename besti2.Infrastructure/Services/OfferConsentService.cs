using besti2.Application.Common;
using besti2.Application.Offers;
using besti2.Domain.Entities;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

public class OfferConsentService(AppDbContext dbContext) : IOfferConsentService
{
    public async Task<IReadOnlyList<OfferConsentDto>> GetMineAsync(string userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.OfferConsents.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Business.Name)
            .Select(c => new OfferConsentDto(c.BusinessId, c.Business.Name, c.Business.Slug, c.Business.City,
                c.CreatedUtc))
            .ToListAsync(cancellationToken);

    public Task<bool> HasAsync(string userId, Guid businessId, CancellationToken cancellationToken = default) =>
        dbContext.OfferConsents.AnyAsync(c => c.UserId == userId && c.BusinessId == businessId, cancellationToken);

    public async Task<string?> AddAsync(string userId, Guid businessId, string source, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Businesses.AnyAsync(b => b.Id == businessId && !b.IsDemo, cancellationToken))
        {
            return "Fant ikke bedriften.";
        }

        if (await HasAsync(userId, businessId, cancellationToken))
        {
            return null;
        }

        dbContext.OfferConsents.Add(New(userId, businessId, source, nowUtc));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Two clicks at the same moment: the first one is saved
        }

        return null;
    }

    public async Task RemoveAsync(string userId, Guid businessId, CancellationToken cancellationToken = default)
    {
        dbContext.OfferConsents.RemoveRange(await dbContext.OfferConsents
            .Where(c => c.UserId == userId && c.BusinessId == businessId).ToListAsync(cancellationToken));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetByUnsubscribeTokenAsync(string token, CancellationToken cancellationToken = default) =>
        IsToken(token)
            ? await dbContext.OfferConsents.AsNoTracking().Where(c => c.UnsubscribeToken == token)
                .Select(c => c.Business.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

    public async Task<bool> UnsubscribeAsync(string token, CancellationToken cancellationToken = default)
    {
        if (!IsToken(token))
        {
            return false;
        }

        var consent = await dbContext.OfferConsents.FirstOrDefaultAsync(c => c.UnsubscribeToken == token,
            cancellationToken);
        if (consent is null)
        {
            return false;
        }

        dbContext.OfferConsents.Remove(consent);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    // Also used by the booking when the customer ticks the box
    public static OfferConsent New(string userId, Guid businessId, string source, DateTime nowUtc) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        BusinessId = businessId,
        Source = source,
        CreatedUtc = nowUtc,
        UnsubscribeToken = SecureToken.New()
    };

    private static bool IsToken(string? token) => token is { Length: >= 20 and <= 64 };
}
