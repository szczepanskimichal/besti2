using System.Security.Cryptography;
using besti2.Application.Businesses;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// "Anbefal BESTI til en kollega": the codes in the links and who counts
public class Referrals(AppDbContext dbContext) : IReferralService
{
    // No 0/O, 1/I/L: the code can be read aloud or typed from a screenshot
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int CodeLength = 6;

    // The code as typed or from the link: letters and digits only, upper case; null = nothing usable
    public static string? Clean(string? code)
    {
        var clean = new string((code ?? "").Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
        return clean.Length is >= 4 and <= 12 ? clean : null;
    }

    // The business behind a code at sign-up; an unknown code is ignored, so a typo never stops the sign-up
    public static async Task<Guid?> FindAsync(AppDbContext dbContext, string? code,
        CancellationToken cancellationToken)
    {
        var clean = Clean(code);
        if (clean is null)
        {
            return null;
        }

        return await dbContext.Businesses.Where(b => b.ReferralCode == clean && !b.IsDemo)
            .Select(b => (Guid?)b.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ReferralDto?> GetMineAsync(Guid businessId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var business = await dbContext.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, cancellationToken);
        if (business is null)
        {
            return null;
        }

        // The first time: a new code, tried again in the rare case it is taken
        for (var attempt = 0; business.ReferralCode is null && attempt < 5; attempt++)
        {
            var code = RandomNumberGenerator.GetString(Alphabet, CodeLength);
            if (await dbContext.Businesses.AnyAsync(b => b.ReferralCode == code, cancellationToken))
            {
                continue;
            }

            business.ReferralCode = code;
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // Someone got the same code at the same moment: try another one
                business.ReferralCode = null;
            }
        }

        if (business.ReferralCode is null)
        {
            return null;
        }

        // A referral counts when the colleague is approved, open and has had a first real visit through BESTI
        var referred = await dbContext.Businesses.AsNoTracking()
            .Where(b => b.ReferredByBusinessId == businessId && b.Id != businessId)
            .Select(b => new
            {
                Counts = b.ApprovedUtc != null && b.SuspendedUtc == null
                         && dbContext.Bookings.Any(k => k.Service.BusinessId == b.Id
                                                        && k.Status == BookingStatus.Bekreftet
                                                        && k.EndUtc < nowUtc)
            })
            .ToListAsync(cancellationToken);
        var counted = referred.Count(r => r.Counts);
        return new ReferralDto(business.ReferralCode, counted, referred.Count - counted,
            Math.Min(counted, ReferralRules.MaxFreeMonths));
    }

    public async Task<ReferrerDto?> GetReferrerAsync(string? code, CancellationToken cancellationToken = default)
    {
        var clean = Clean(code);
        if (clean is null)
        {
            return null;
        }

        return await dbContext.Businesses.AsNoTracking()
            .Where(b => b.ReferralCode == clean && !b.IsDemo && !b.IsHidden && b.SuspendedUtc == null)
            .Select(b => new ReferrerDto(b.Name))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
