using besti2.Application.Bookings;
using besti2.Application.Common;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services.Bookings;

// "Bekreft at du kommer": the customer's yes from the e-mail link or Min BESTI. Saying yes twice is fine;
// a cancelled, moved or started visit cannot be confirmed
public class AttendanceService(AppDbContext dbContext) : IAttendanceService
{
    public async Task<AttendanceDto?> GetAsync(string token, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var hash = SecureToken.Hash(token);
        return await dbContext.Bookings.AsNoTracking()
            .Where(b => b.AttendanceTokenHash == hash && b.Status == BookingStatus.Bekreftet && b.StartUtc > nowUtc)
            .Select(b => new AttendanceDto(b.Service.Business.Name, (b.ExtraServices == null ? b.Service.Name : b.Service.Name + " + " + b.ExtraServices),
                b.Employee.Name + " " + b.Employee.LastName, b.StartUtc, b.Service.Business.PhoneNumber,
                b.AttendanceConfirmedUtc != null))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<AttendanceOutcome> ConfirmAsync(string token, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return AttendanceOutcome.NotFound;
        }

        var hash = SecureToken.Hash(token);
        var booking = await dbContext.Bookings
            .FirstOrDefaultAsync(b => b.AttendanceTokenHash == hash, cancellationToken);
        return await ConfirmAsync(booking, nowUtc, cancellationToken);
    }

    public async Task<AttendanceOutcome> ConfirmMineAsync(Guid bookingId, string customerUserId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        // Only the customer's own visit, and only once the question has been asked
        var booking = await dbContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerUserId == customerUserId
                                                      && b.AttendanceTokenHash != null, cancellationToken);
        return await ConfirmAsync(booking, nowUtc, cancellationToken);
    }

    private async Task<AttendanceOutcome> ConfirmAsync(Booking? booking, DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (booking is null || booking.Status != BookingStatus.Bekreftet)
        {
            return AttendanceOutcome.NotFound;
        }

        if (booking.StartUtc <= nowUtc)
        {
            return AttendanceOutcome.TooLate;
        }

        booking.AttendanceConfirmedUtc ??= nowUtc;
        // The question "Kommer du?" is answered: it leaves the customer's bell
        if (booking.CustomerUserId is not null)
        {
            dbContext.Notifications.RemoveRange(await dbContext.Notifications
                .Where(n => n.UserId == booking.CustomerUserId && n.BookingId == booking.Id
                                                                && n.Text.StartsWith(AskText))
                .ToListAsync(cancellationToken));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return AttendanceOutcome.Confirmed;
    }

    // The start of the bell text from BookingReminder, so the answered question can be found again
    public const string AskText = "Kommer du?";
}
