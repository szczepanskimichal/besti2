using besti2.Application.BookingChat;
using besti2.Application.Common;
using besti2.Application.Email;
using besti2.Application.Images;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// "Meldinger" on a visit (decided 2026-12-16): the customer and the business talk about one booking right in
// BESTI ("Jeg er 10 min forsinket", an inspiration photo) instead of SMS or Instagram. A new message rings the
// bell (and the phone); if nobody has read it after 15 minutes, an e-mail goes out (at most one an hour)
// images/storage: the photo (left out in tests that do not send photos)
public class BookingChatService(
    AppDbContext dbContext,
    IEmailService emailService,
    string webBaseUrl,
    IBusinessImageService? images = null,
    IImageStorage? storage = null) : IBookingChatService
{
    public static string CustomerLink(Guid bookingId) => $"/min-besti/meldinger/{bookingId}";
    public static string PanelLink(Guid bookingId) => $"/panel/meldinger/{bookingId}";

    public async Task<BookingChatDto?> GetForCustomerAsync(string userId, Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await dbContext.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerUserId == userId, cancellationToken);
        return booking is null ? null : await ChatAsync(booking, fromBusiness: false, cancellationToken);
    }

    public async Task<BookingChatDto?> GetForBusinessAsync(Guid businessId, Guid bookingId,
        CancellationToken cancellationToken = default)
    {
        var booking = await ForBusiness(businessId)
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
        return booking is null ? null : await ChatAsync(booking, fromBusiness: true, cancellationToken);
    }

    public async Task<SendMessageResult> SendAsCustomerAsync(string userId, Guid bookingId, string? text,
        Stream? photo, long photoLength, CancellationToken cancellationToken = default)
    {
        var booking = await dbContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerUserId == userId, cancellationToken);
        return booking is null
            ? new SendMessageResult(SendMessageOutcome.NotFound)
            : await SendAsync(booking, fromBusiness: false, text, photo, photoLength, cancellationToken);
    }

    public async Task<SendMessageResult> SendAsBusinessAsync(Guid businessId, Guid bookingId, string? text,
        Stream? photo, long photoLength, CancellationToken cancellationToken = default)
    {
        var booking = await ForBusiness(businessId).AsTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId, cancellationToken);
        return booking is null
            ? new SendMessageResult(SendMessageOutcome.NotFound)
            : await SendAsync(booking, fromBusiness: true, text, photo, photoLength, cancellationToken);
    }

    public async Task<IReadOnlyList<UnreadMessagesDto>> GetUnreadForCustomerAsync(string userId,
        CancellationToken cancellationToken = default) =>
        await Unread(dbContext.BookingMessages.Where(m => m.FromBusiness && m.Booking.CustomerUserId == userId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<UnreadMessagesDto>> GetUnreadForBusinessAsync(Guid businessId,
        CancellationToken cancellationToken = default) =>
        await Unread(dbContext.BookingMessages.Where(m => !m.FromBusiness
                                                          && m.Booking.Service.BusinessId == businessId))
            .ToListAsync(cancellationToken);

    public async Task<int> SendUnreadEmailsAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var dueBefore = nowUtc.AddMinutes(-BookingChatRules.EmailAfterMinutes);
        var quietSince = nowUtc.AddMinutes(-BookingChatRules.EmailQuietMinutes);
        var due = await dbContext.BookingMessages
            .Where(m => m.ReadUtc == null && m.EmailedUtc == null && m.CreatedUtc <= dueBefore)
            .OrderBy(m => m.CreatedUtc)
            .Take(500)
            .ToListAsync(cancellationToken);
        var sent = 0;
        foreach (var group in due.GroupBy(m => new { m.BookingId, m.FromBusiness }))
        {
            // Still within the hour after the last e-mail for this chat and direction: the next run takes it
            var recentlyMailed = await dbContext.BookingMessages.AnyAsync(
                m => m.BookingId == group.Key.BookingId && m.FromBusiness == group.Key.FromBusiness
                                                        && m.EmailedUtc > quietSince, cancellationToken);
            if (recentlyMailed)
            {
                continue;
            }

            var info = await dbContext.Bookings.AsNoTracking()
                .Where(b => b.Id == group.Key.BookingId)
                .Select(b => new
                {
                    b.CustomerName, b.CustomerEmail, b.StartUtc, BusinessId = b.Service.BusinessId,
                    BusinessName = b.Service.Business.Name, ServiceName = (b.ExtraServices == null ? b.Service.Name : b.Service.Name + " + " + b.ExtraServices)
                })
                .FirstAsync(cancellationToken);
            var latest = group.Last();
            var preview = latest.Text.Length > 0 ? latest.Text : "(et bilde)";
            var count = group.Count();
            var many = count > 1 ? $" ({count} nye meldinger)" : "";
            var when = OsloTime.Format(info.StartUtc);

            string? to;
            string subject;
            string body;
            if (group.Key.FromBusiness)
            {
                // To the customer (an anonymized visit has no address that works)
                to = info.CustomerEmail.Length > 0 && info.CustomerEmail != BookingAnonymizer.AnonymizedEmail
                    ? info.CustomerEmail
                    : null;
                subject = $"Ny melding fra {info.BusinessName}";
                body = $"Hei {FirstName(info.CustomerName)}!\n\n" +
                       $"{info.BusinessName} har skrevet til deg om timen din ({info.ServiceName}, {when}){many}:\n\n" +
                       $"«{preview}»\n\n" +
                       $"Les og svar her: {webBaseUrl}{CustomerLink(group.Key.BookingId)}\n\n" +
                       "Hilsen BESTI";
            }
            else
            {
                to = await dbContext.Users
                    .Where(u => u.BusinessId == info.BusinessId && u.EmailConfirmed)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync(cancellationToken);
                subject = $"Ny melding fra {info.CustomerName}";
                body = "Hei!\n\n" +
                       $"{info.CustomerName} har skrevet om timen ({info.ServiceName}, {when}){many}:\n\n" +
                       $"«{preview}»\n\n" +
                       $"Les og svar her: {webBaseUrl}{PanelLink(group.Key.BookingId)}\n\n" +
                       "Hilsen BESTI";
            }

            if (to is not null)
            {
                await emailService.SendAsync(to, subject, body, cancellationToken);
                sent++;
            }

            // Marked also without an address, so the same messages are not looked at again every run
            foreach (var message in group)
            {
                message.EmailedUtc = nowUtc;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return sent;
    }

    private async Task<SendMessageResult> SendAsync(Booking booking, bool fromBusiness, string? text, Stream? photo,
        long photoLength, CancellationToken cancellationToken)
    {
        var clean = text?.Trim() ?? "";
        if (clean.Length > BookingChatRules.MaxMessageLength)
        {
            return new SendMessageResult(SendMessageOutcome.Invalid,
                $"Meldingen kan være maks {BookingChatRules.MaxMessageLength} tegn.");
        }

        if (clean.Length == 0 && photo is null)
        {
            return new SendMessageResult(SendMessageOutcome.Invalid, "Skriv en melding eller velg et bilde.");
        }

        var nowUtc = DateTime.UtcNow;
        if (!BookingChatRules.IsOpen(booking.EndUtc, booking.Status == BookingStatus.Avlyst, nowUtc))
        {
            return new SendMessageResult(SendMessageOutcome.Closed, ClosedText(booking));
        }

        var count = await dbContext.BookingMessages.CountAsync(m => m.BookingId == booking.Id, cancellationToken);
        if (count >= BookingChatRules.MaxMessagesPerBooking)
        {
            return new SendMessageResult(SendMessageOutcome.TooMany,
                "Det er mange meldinger på denne timen. Ring heller, så er det raskere.");
        }

        string? photoFile = null;
        if (photo is not null)
        {
            if (images is null)
            {
                return new SendMessageResult(SendMessageOutcome.Invalid, "Kunne ikke lagre bildet.");
            }

            // The same checks and size as a review photo (shrunk, saved as WebP with a random name)
            var (fileName, error) = await images.SaveReviewPhotoAsync(photo, photoLength, cancellationToken);
            if (fileName is null)
            {
                return new SendMessageResult(SendMessageOutcome.Invalid, error ?? "Kunne ikke lagre bildet.");
            }

            photoFile = fileName;
        }

        dbContext.BookingMessages.Add(new BookingMessage
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            FromBusiness = fromBusiness,
            Text = clean,
            PhotoFileName = photoFile,
            CreatedUtc = nowUtc
        });

        // Writing means the writer has seen what the other side said
        await MarkReadAsync(booking.Id, readerIsBusiness: fromBusiness, nowUtc, cancellationToken);
        await RingAsync(booking, fromBusiness, clean.Length > 0 ? clean : "📷 Bilde", nowUtc, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SendMessageResult(SendMessageOutcome.Sent);
    }

    // The bell (and with it the push to the phone). Only while the previous bell for this chat is unread,
    // so a quick back-and-forth is one bell, not ten
    private async Task RingAsync(Booking booking, bool fromBusiness, string text, DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var names = await dbContext.Services.AsNoTracking()
            .Where(s => s.Id == booking.ServiceId)
            .Select(s => new { s.BusinessId, s.Business.Name })
            .FirstAsync(cancellationToken);
        var link = fromBusiness ? CustomerLink(booking.Id) : PanelLink(booking.Id);
        var waiting = await dbContext.Notifications.AnyAsync(
            n => n.Link == link && n.ReadUtc == null
                                && (fromBusiness ? n.UserId == booking.CustomerUserId : n.BusinessId == names.BusinessId),
            cancellationToken);
        if (waiting || (fromBusiness && booking.CustomerUserId is null))
        {
            return;
        }

        var preview = text.Length <= 80 ? text : text[..79] + "…";
        var author = fromBusiness ? names.Name : FirstName(booking.CustomerName);
        dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = fromBusiness ? booking.CustomerUserId : null,
            BusinessId = fromBusiness ? null : names.BusinessId,
            BookingId = booking.Id,
            Text = $"💬 {author}: «{preview}»",
            Link = link,
            CreatedUtc = nowUtc
        });
    }

    private async Task<BookingChatDto> ChatAsync(Booking booking, bool fromBusiness,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        await MarkReadAsync(booking.Id, readerIsBusiness: fromBusiness, nowUtc, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var info = await dbContext.Bookings.AsNoTracking()
            .Where(b => b.Id == booking.Id)
            .Select(b => new
            {
                BusinessName = b.Service.Business.Name, b.Service.Business.Slug, ServiceName = (b.ExtraServices == null ? b.Service.Name : b.Service.Name + " + " + b.ExtraServices),
                EmployeeName = b.Employee.Name
            })
            .FirstAsync(cancellationToken);
        var messages = await dbContext.BookingMessages.AsNoTracking()
            .Where(m => m.BookingId == booking.Id)
            .OrderBy(m => m.CreatedUtc)
            .ToListAsync(cancellationToken);
        var cancelled = booking.Status == BookingStatus.Avlyst;
        var open = BookingChatRules.IsOpen(booking.EndUtc, cancelled, nowUtc);
        return new BookingChatDto(
            booking.Id, info.BusinessName, info.Slug, booking.CustomerName, info.ServiceName, info.EmployeeName,
            booking.StartUtc, booking.Status.ToString(), open,
            open ? null : cancelled ? "avlyst" : "utlopt",
            fromBusiness ? BookingChatRules.BusinessQuickReplies : BookingChatRules.CustomerQuickReplies,
            messages.Select(m => new BookingMessageDto(m.Id, m.FromBusiness == fromBusiness, m.Text,
                m.PhotoFileName is null ? null : storage?.GetUrl(m.PhotoFileName), m.CreatedUtc,
                m.ReadUtc != null)).ToList());
    }

    // What the other side wrote is read now; their bell about this chat too
    private async Task MarkReadAsync(Guid bookingId, bool readerIsBusiness, DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var unread = await dbContext.BookingMessages
            .Where(m => m.BookingId == bookingId && m.FromBusiness != readerIsBusiness && m.ReadUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var message in unread)
        {
            message.ReadUtc = nowUtc;
        }

        var link = readerIsBusiness ? PanelLink(bookingId) : CustomerLink(bookingId);
        var bells = await dbContext.Notifications
            .Where(n => n.Link == link && n.ReadUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var bell in bells)
        {
            bell.ReadUtc = nowUtc;
        }
    }

    // Only visits booked with a customer account: a walk-in or a phone booking has nobody to write to
    private IQueryable<Booking> ForBusiness(Guid businessId) => dbContext.Bookings.AsNoTracking()
        .Where(b => b.Service.BusinessId == businessId && b.CustomerUserId != null);

    private static IQueryable<UnreadMessagesDto> Unread(IQueryable<BookingMessage> messages) => messages
        .Where(m => m.ReadUtc == null)
        .GroupBy(m => m.BookingId)
        .Select(g => new UnreadMessagesDto(g.Key, g.Count()));

    private static string ClosedText(Booking booking) => booking.Status == BookingStatus.Avlyst
        ? "Timen er avlyst, så du kan ikke sende flere meldinger her."
        : $"Meldingene stenger {BookingChatRules.OpenDaysAfterVisit} dager etter timen.";

    private static string FirstName(string name) => name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .FirstOrDefault() ?? name;
}
