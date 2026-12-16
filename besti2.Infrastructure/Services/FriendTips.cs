using System.Security.Cryptography;
using besti2.Application.Customers;
using besti2.Application.Loyalty;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// "Tips en venn": the share link is /{slug}?tips=CODE, where CODE belongs to the customer who shares it.
// A friend who books through it becomes a FriendTip when the rules allow it; the extra stamps are counted
// from the tips whose first visit has taken place (see BonusAsync), never stored as a number
public class FriendTips(AppDbContext dbContext) : IFriendTipService
{
    // No 0/O, 1/I/L, like the business referral codes
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int CodeLength = 7;

    private static readonly TimeZoneInfo Oslo = besti2.Application.Bookings.SlotCalculator.Oslo;

    // Letters and digits only, upper case; null = nothing usable
    public static string? Clean(string? code)
    {
        var clean = new string((code ?? "").Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
        return clean.Length is >= 5 and <= 12 ? clean : null;
    }

    // The customer's own code, made the first time it is needed
    public static async Task<string?> GetOrMakeCodeAsync(AppDbContext dbContext, string userId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        if (user.TipsCode is not null)
        {
            return user.TipsCode;
        }

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = RandomNumberGenerator.GetString(Alphabet, CodeLength);
            if (await dbContext.Users.AnyAsync(u => u.TipsCode == code, cancellationToken))
            {
                continue;
            }

            user.TipsCode = code;
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                return code;
            }
            catch (DbUpdateException)
            {
                // Taken in the same second by someone else: try another
                user.TipsCode = null;
            }
        }

        return null;
    }

    public async Task<FriendTipInviteDto?> GetInviteAsync(string code, Guid businessId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var referrerId = await FindReferrerAsync(dbContext, code, businessId, nowUtc, cancellationToken);
        if (referrerId is null)
        {
            return null;
        }

        var name = await dbContext.Users.AsNoTracking()
            .Where(u => u.Id == referrerId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);
        var firstName = (name ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return new FriendTipInviteDto(string.IsNullOrEmpty(firstName) ? "En venn" : firstName);
    }

    // The customer behind a code, only when the business has a stamp card and the customer has had a visit
    // there (a tip comes from a real customer)
    private static async Task<string?> FindReferrerAsync(AppDbContext dbContext, string? code, Guid businessId,
        DateTime nowUtc, CancellationToken cancellationToken)
    {
        var clean = Clean(code);
        if (clean is null)
        {
            return null;
        }

        var hasCard = await dbContext.Businesses.AnyAsync(
            b => b.Id == businessId && b.LoyaltyVisits != null && !b.IsDemo, cancellationToken);
        if (!hasCard)
        {
            return null;
        }

        var userId = await dbContext.Users.Where(u => u.TipsCode == clean).Select(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (userId is null)
        {
            return null;
        }

        var visited = await dbContext.Bookings.AnyAsync(b => b.CustomerUserId == userId
                                                             && b.Service.BusinessId == businessId
                                                             && b.Status == BookingStatus.Bekreftet
                                                             && b.EndUtc <= nowUtc, cancellationToken);
        return visited ? userId : null;
    }

    // Called right after a booking is saved. Saves a tip only for a new customer of the business, never for the
    // sender themselves (same account, phone or e-mail) and at most MaxPerMonth per sender. An unusable code is
    // ignored: the booking itself always goes through. Returns true when a tip was saved
    public static async Task<bool> TryAddAsync(AppDbContext dbContext, Booking booking, Guid businessId,
        string? code, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (booking.CustomerUserId is not string friendId)
        {
            return false;
        }

        var referrerId = await FindReferrerAsync(dbContext, code, businessId, nowUtc, cancellationToken);
        if (referrerId is null || referrerId == friendId)
        {
            return false;
        }

        // Not the sender under another account: the sender's e-mail and phone numbers (account and visits)
        var phone = CustomerKey.Digits(booking.CustomerPhone);
        var email = booking.CustomerEmail.Trim().ToLowerInvariant();
        var friendEmail = await dbContext.Users.Where(u => u.Id == friendId).Select(u => u.NormalizedEmail)
            .FirstOrDefaultAsync(cancellationToken);
        var referrer = await dbContext.Users.Where(u => u.Id == referrerId)
            .Select(u => new { u.NormalizedEmail, u.PhoneNumber })
            .FirstAsync(cancellationToken);
        var referrerContacts = await dbContext.Bookings.Where(b => b.CustomerUserId == referrerId)
            .Select(b => new { b.CustomerPhone, b.CustomerEmail })
            .Distinct()
            .ToListAsync(cancellationToken);
        var referrerEmails = referrerContacts.Select(c => c.CustomerEmail.Trim().ToLowerInvariant())
            .Append((referrer.NormalizedEmail ?? "").ToLowerInvariant())
            .Where(e => e != "")
            .ToHashSet();
        var referrerPhones = referrerContacts.Select(c => CustomerKey.Digits(c.CustomerPhone))
            .Append(CustomerKey.Digits(referrer.PhoneNumber ?? ""))
            .Where(p => p.Length >= 8)
            .ToHashSet();
        if (referrerEmails.Contains(email) || referrerEmails.Contains((friendEmail ?? "").ToLowerInvariant())
                                           || referrerPhones.Contains(phone))
        {
            return false;
        }

        // Only a new customer: no other visit here (any status but cancelled), and not in the imported customers
        if (await dbContext.Bookings.AnyAsync(b => b.Id != booking.Id && b.Service.BusinessId == businessId
                                                   && b.Status != BookingStatus.Avlyst
                                                   && (b.CustomerUserId == friendId || b.CustomerEmail == email),
                cancellationToken))
        {
            return false;
        }

        // Phone numbers are typed in many ways ("+47 912 34 567"): compared on the digits
        var phones = await dbContext.Bookings
            .Where(b => b.Id != booking.Id && b.Service.BusinessId == businessId && b.Status != BookingStatus.Avlyst)
            .Select(b => b.CustomerPhone)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (phone.Length >= 8 && phones.Any(p => CustomerKey.Digits(p) == phone))
        {
            return false;
        }

        if (await dbContext.ImportedCustomers.AnyAsync(c => c.BusinessId == businessId
                                                            && (c.PhoneKey == phone || c.Email == email),
                cancellationToken)
            || await dbContext.FriendTips.AnyAsync(t => t.BusinessId == businessId && t.FriendUserId == friendId,
                cancellationToken))
        {
            return false;
        }

        // At most MaxPerMonth per sender in this calendar month (Oslo)
        var local = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, Oslo);
        var monthStartUtc = TimeZoneInfo.ConvertTimeToUtc(new DateTime(local.Year, local.Month, 1), Oslo);
        var thisMonth = await dbContext.FriendTips.CountAsync(
            t => t.ReferrerUserId == referrerId && t.CreatedUtc >= monthStartUtc, cancellationToken);
        if (thisMonth >= FriendTipRules.MaxPerMonth)
        {
            return false;
        }

        dbContext.FriendTips.Add(new FriendTip
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            ReferrerUserId = referrerId,
            FriendUserId = friendId,
            FriendBookingId = booking.Id,
            CreatedUtc = nowUtc
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Two bookings in the same second: the unique index keeps one tip per friend and business
            return false;
        }
    }

    // Extra stamps per (business, customer): one for the sender and one for the friend for every tip whose
    // first visit has taken place since the business's stamp card started. Limited to one business or customer
    public static async Task<Dictionary<(Guid BusinessId, string UserId), int>> BonusAsync(AppDbContext dbContext,
        DateTime nowUtc, Guid? businessId, string? userId, CancellationToken cancellationToken)
    {
        var tips = dbContext.FriendTips.AsNoTracking()
            .Where(t => t.FriendBooking.Status == BookingStatus.Bekreftet
                        && t.FriendBooking.EndUtc <= nowUtc
                        && t.Business.LoyaltyStartUtc != null
                        && t.FriendBooking.StartUtc >= t.Business.LoyaltyStartUtc);
        if (businessId is Guid id)
        {
            tips = tips.Where(t => t.BusinessId == id);
        }

        if (userId is not null)
        {
            tips = tips.Where(t => t.ReferrerUserId == userId || t.FriendUserId == userId);
        }

        var rows = await tips.Select(t => new { t.BusinessId, t.ReferrerUserId, t.FriendUserId })
            .ToListAsync(cancellationToken);
        var bonus = new Dictionary<(Guid, string), int>();
        foreach (var row in rows)
        {
            foreach (var user in new[] { row.ReferrerUserId, row.FriendUserId })
            {
                if (userId is null || user == userId)
                {
                    bonus[(row.BusinessId, user)] = bonus.GetValueOrDefault((row.BusinessId, user)) + 1;
                }
            }
        }

        return bonus;
    }
}
