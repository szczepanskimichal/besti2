using besti2.Application.Email;
using besti2.Application.Images;
using besti2.Application.Reports;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace besti2.Infrastructure.Services;

// "Rapporter" and "Blokker" (decided 2026-12-21, needed for Google Play): anyone can report a review or a message
// they can see; the report is saved for /admin and e-mailed to BESTI's inbox at once. In a BESTI-chat a customer
// can also block another customer. BESTI then hides the review or deletes the message from /admin
// storage: deletes the photo of a removed message (left out in tests)
public class ReportService(
    AppDbContext dbContext,
    IEmailService emailService,
    ILogger<ReportService> logger,
    string inbox = "post@bestiapp.no",
    string webBaseUrl = "http://localhost:3000",
    IImageStorage? storage = null) : IReportService
{
    private const string Photo = "[bilde]";

    private record Target(Guid? BusinessId, string? AuthorUserId, string AuthorLabel, string Text);

    public async Task<string?> ReportAsync(string reporterUserId, string reporterEmail, Guid? panelBusinessId,
        ReportRequest request, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ReportKind>(request.Kind, ignoreCase: true, out var kind) || !Enum.IsDefined(kind))
        {
            return "Ukjent type rapport.";
        }

        if (request.Reason is null || !ReportRules.Reasons.ContainsKey(request.Reason))
        {
            return "Velg hva som er galt.";
        }

        var details = string.IsNullOrWhiteSpace(request.Details) ? null : request.Details.Trim();
        if (details is { Length: > ReportRules.MaxDetailsLength })
        {
            return $"Beskrivelsen kan være maks {ReportRules.MaxDetailsLength} tegn.";
        }

        var target = await FindTargetAsync(kind, request.TargetId, reporterUserId, panelBusinessId, cancellationToken);
        if (target is null)
        {
            return "Fant ikke det du vil rapportere.";
        }

        // The same thing twice while BESTI has not looked at it yet: already on its way
        if (await dbContext.ContentReports.AnyAsync(r => r.ReporterUserId == reporterUserId && r.Kind == kind
                                                         && r.TargetId == request.TargetId && r.HandledUtc == null,
                cancellationToken))
        {
            return null;
        }

        var since = nowUtc.AddDays(-1);
        if (await dbContext.ContentReports.CountAsync(r => r.ReporterUserId == reporterUserId && r.CreatedUtc > since,
                cancellationToken) >= ReportRules.MaxPerDay)
        {
            return "Du har sendt mange rapporter i dag. Skriv gjerne til post@bestiapp.no.";
        }

        var report = new ContentReport
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            TargetId = request.TargetId,
            BusinessId = target.BusinessId,
            ReporterUserId = reporterUserId,
            ReporterEmail = reporterEmail,
            AuthorUserId = target.AuthorUserId,
            AuthorLabel = Cut(target.AuthorLabel, 300),
            Reason = request.Reason,
            Details = details,
            ContentText = Cut(target.Text, 2000),
            CreatedUtc = nowUtc
        };
        dbContext.ContentReports.Add(report);
        await dbContext.SaveChangesAsync(cancellationToken);

        // The report is saved either way; a failed e-mail only shows in /admin
        try
        {
            var body = $"Ny rapport: {KindLabel(kind)}\n" +
                       $"Grunn: {ReportRules.Reasons[request.Reason]}\n" +
                       (details is null ? "" : $"Beskrivelse: {details}\n") +
                       $"Rapportert av: {reporterEmail}\n" +
                       $"Skrevet av: {report.AuthorLabel}\n\n" +
                       $"Innhold:\n{report.ContentText}\n\n" +
                       $"Admin: {webBaseUrl}/admin/rapporter\n";
            await emailService.SendAsync(inbox, $"Rapport: {KindLabel(kind)}", body, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not e-mail report {ReportId}", report.Id);
        }

        return null;
    }

    public async Task<BlockOutcome> BlockAsync(string userId, Guid inviteMessageId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var message = await dbContext.InviteMessages.AsNoTracking()
            .Where(m => m.Id == inviteMessageId)
            .Select(m => new { m.UserId, m.InviteId, m.Invite.InviterUserId })
            .FirstOrDefaultAsync(cancellationToken);
        if (message is null || !await InChatAsync(message.InviteId, message.InviterUserId, userId, cancellationToken))
        {
            return BlockOutcome.NotFound;
        }

        if (message.UserId is null || message.UserId == userId)
        {
            return BlockOutcome.Invalid;
        }

        if (!await dbContext.UserBlocks.AnyAsync(b => b.BlockerUserId == userId && b.BlockedUserId == message.UserId,
                cancellationToken))
        {
            dbContext.UserBlocks.Add(new UserBlock
            {
                Id = Guid.NewGuid(), BlockerUserId = userId, BlockedUserId = message.UserId, CreatedUtc = nowUtc
            });
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                // A double tap: the first one already blocked
            }
        }

        return BlockOutcome.Done;
    }

    public async Task<bool> UnblockAsync(string userId, Guid blockId, CancellationToken cancellationToken = default)
    {
        var block = await dbContext.UserBlocks.FirstOrDefaultAsync(b => b.Id == blockId && b.BlockerUserId == userId,
            cancellationToken);
        if (block is null)
        {
            return false;
        }

        dbContext.UserBlocks.Remove(block);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<AdminReportDto>> GetForAdminAsync(CancellationToken cancellationToken = default)
    {
        var reports = await dbContext.ContentReports.AsNoTracking()
            .OrderBy(r => r.HandledUtc != null)
            .ThenByDescending(r => r.CreatedUtc)
            .Take(200)
            .ToListAsync(cancellationToken);
        var businessIds = reports.Where(r => r.BusinessId != null).Select(r => r.BusinessId!.Value).Distinct().ToList();
        var businesses = await dbContext.Businesses.AsNoTracking()
            .Where(b => businessIds.Contains(b.Id))
            .Select(b => new { b.Id, b.Name, b.Slug })
            .ToDictionaryAsync(b => b.Id, cancellationToken);

        return reports.Select(r =>
        {
            var business = r.BusinessId is { } id ? businesses.GetValueOrDefault(id) : null;
            var link = r.Kind == ReportKind.Vurdering && business is not null && r.ContentRemovedUtc is null
                ? $"/{business.Slug}#vurderinger"
                : null;
            return new AdminReportDto(r.Id, KindLabel(r.Kind), ReportRules.Reasons.GetValueOrDefault(r.Reason, r.Reason),
                r.Details, r.ContentText, r.AuthorLabel, r.ReporterEmail, business?.Name, link, r.CreatedUtc,
                r.HandledUtc, r.ContentRemovedUtc);
        }).ToList();
    }

    public async Task<bool> SetHandledAsync(Guid id, bool handled, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var report = await dbContext.ContentReports.FindAsync([id], cancellationToken);
        if (report is null)
        {
            return false;
        }

        report.HandledUtc = handled ? nowUtc : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RemoveContentAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var report = await dbContext.ContentReports.FindAsync([id], cancellationToken);
        if (report is null)
        {
            return false;
        }

        string? photo = null;
        switch (report.Kind)
        {
            case ReportKind.Vurdering:
                var review = await dbContext.Reviews.FindAsync([report.TargetId], cancellationToken);
                if (review is { HiddenUtc: null })
                {
                    review.HiddenUtc = nowUtc;
                    review.HiddenReason = $"Rapportert: {ReportRules.Reasons.GetValueOrDefault(report.Reason, report.Reason)}";
                }

                break;
            case ReportKind.Melding:
                var message = await dbContext.BookingMessages.FindAsync([report.TargetId], cancellationToken);
                if (message is not null)
                {
                    photo = message.PhotoFileName;
                    dbContext.BookingMessages.Remove(message);
                }

                break;
            case ReportKind.Sammen:
                var line = await dbContext.InviteMessages.FindAsync([report.TargetId], cancellationToken);
                if (line is not null)
                {
                    dbContext.InviteReactions.RemoveRange(await dbContext.InviteReactions
                        .Where(r => r.MessageId == line.Id).ToListAsync(cancellationToken));
                    dbContext.InviteMessages.Remove(line);
                }

                break;
        }

        // Every open report about the same thing is answered by this
        var same = await dbContext.ContentReports
            .Where(r => r.Kind == report.Kind && r.TargetId == report.TargetId)
            .ToListAsync(cancellationToken);
        foreach (var r in same)
        {
            r.HandledUtc ??= nowUtc;
            r.ContentRemovedUtc = nowUtc;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (photo is not null)
        {
            await (storage?.DeleteAsync(photo, cancellationToken) ?? Task.CompletedTask);
        }

        return true;
    }

    public async Task<int> DeleteOldAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var before = nowUtc.AddDays(-ReportRules.KeepHandledDays);
        var old = await dbContext.ContentReports.Where(r => r.HandledUtc != null && r.HandledUtc < before)
            .Take(1000)
            .ToListAsync(cancellationToken);
        dbContext.ContentReports.RemoveRange(old);
        await dbContext.SaveChangesAsync(cancellationToken);
        return old.Count;
    }

    // Only what the reporter can see: a public review, a message from the other side of their own visit,
    // or a line someone else wrote in a BESTI-chat they are in
    private async Task<Target?> FindTargetAsync(ReportKind kind, Guid targetId, string userId, Guid? panelBusinessId,
        CancellationToken cancellationToken)
    {
        switch (kind)
        {
            case ReportKind.Vurdering:
            {
                var review = await dbContext.Reviews.AsNoTracking()
                    .Where(r => r.Id == targetId && r.HiddenUtc == null)
                    .Select(r => new { r.BusinessId, r.CustomerUserId, r.CustomerName, r.Stars, r.Comment, r.PhotoFileName })
                    .FirstOrDefaultAsync(cancellationToken);
                if (review is null || (panelBusinessId is not null && review.BusinessId != panelBusinessId))
                {
                    return null;
                }

                var email = await EmailOfAsync(review.CustomerUserId, cancellationToken);
                return new Target(review.BusinessId, review.CustomerUserId,
                    $"Kunde {review.CustomerName}{(email is null ? "" : $" ({email})")}",
                    $"{review.Stars} stjerner. {review.Comment}{(review.PhotoFileName is null ? "" : $" {Photo}")}".Trim());
            }
            case ReportKind.Melding:
            {
                var message = await dbContext.BookingMessages.AsNoTracking()
                    .Where(m => m.Id == targetId)
                    .Select(m => new
                    {
                        m.FromBusiness, m.Text, m.PhotoFileName, m.Booking.CustomerUserId, m.Booking.CustomerName,
                        m.Booking.CustomerEmail, m.Booking.Service.BusinessId
                    })
                    .FirstOrDefaultAsync(cancellationToken);
                // A customer reports what the business wrote to them, a business what its customer wrote
                var allowed = message is not null && (panelBusinessId is null
                    ? message.CustomerUserId == userId && message.FromBusiness
                    : message.BusinessId == panelBusinessId && !message.FromBusiness);
                if (!allowed)
                {
                    return null;
                }

                var text = $"{message!.Text}{(message.PhotoFileName is null ? "" : $" {Photo}")}".Trim();
                return message.FromBusiness
                    ? new Target(message.BusinessId, null, "Bedriften", text)
                    : new Target(message.BusinessId, message.CustomerUserId,
                        $"Kunde {message.CustomerName} ({message.CustomerEmail})", text);
            }
            case ReportKind.Sammen:
            {
                if (panelBusinessId is not null)
                {
                    return null;
                }

                var line = await dbContext.InviteMessages.AsNoTracking()
                    .Where(m => m.Id == targetId)
                    .Select(m => new { m.UserId, m.Text, m.InviteId, m.Invite.InviterUserId })
                    .FirstOrDefaultAsync(cancellationToken);
                if (line?.UserId is null || line.UserId == userId
                                         || !await InChatAsync(line.InviteId, line.InviterUserId, userId, cancellationToken))
                {
                    return null;
                }

                var author = await dbContext.Users.AsNoTracking().Where(u => u.Id == line.UserId)
                    .Select(u => new { u.FullName, u.Email }).FirstOrDefaultAsync(cancellationToken);
                return new Target(null, line.UserId,
                    $"Kunde {author?.FullName} ({author?.Email}) i BESTI-chat", line.Text);
            }
            default:
                return null;
        }
    }

    // The inviter and the friends who joined (like the BESTI-chat itself)
    private async Task<bool> InChatAsync(Guid inviteId, string inviterUserId, string userId,
        CancellationToken cancellationToken) =>
        inviterUserId == userId || await dbContext.Bookings.AnyAsync(
            b => b.InviteId == inviteId && b.Status != BookingStatus.Avlyst && b.CustomerUserId == userId,
            cancellationToken);

    private async Task<string?> EmailOfAsync(string userId, CancellationToken cancellationToken) =>
        await dbContext.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

    private static string KindLabel(ReportKind kind) => kind switch
    {
        ReportKind.Vurdering => "Vurdering",
        ReportKind.Melding => "Melding ved time",
        _ => "BESTI-chat"
    };

    private static string Cut(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
}
