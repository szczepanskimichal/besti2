using besti2.Application.Email;
using besti2.Application.Feedbacks;
using besti2.Domain.Entities;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace besti2.Infrastructure.Services;

// "Gi oss tilbakemelding": saved for /admin and e-mailed to BESTI's inbox at once
public class FeedbackService(
    AppDbContext dbContext,
    IEmailService emailService,
    ILogger<FeedbackService> logger,
    string inbox = "post@bestiapp.no",
    string webBaseUrl = "http://localhost:3000") : IFeedbackService
{
    private const int ScreenshotMaxSize = 1600;

    public async Task<string?> SendAsync(Guid businessId, string fromEmail, string? text, string? page,
        Stream? screenshot, long screenshotLength, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var clean = text?.Trim() ?? "";
        if (clean.Length == 0)
        {
            return "Skriv hva du vil si til oss.";
        }

        if (clean.Length > FeedbackRules.MaxTextLength)
        {
            return $"Meldingen kan være maks {FeedbackRules.MaxTextLength} tegn.";
        }

        var since = nowUtc.AddDays(-1);
        if (await dbContext.Feedbacks.CountAsync(f => f.BusinessId == businessId && f.CreatedUtc > since,
                cancellationToken) >= FeedbackRules.MaxPerDay)
        {
            return "Du har sendt mange meldinger i dag. Skriv gjerne til post@bestiapp.no.";
        }

        byte[]? image = null;
        if (screenshot is not null && screenshotLength > 0)
        {
            var (webp, error) = await BusinessImageService.ReadAsWebpAsync(screenshot, screenshotLength,
                ScreenshotMaxSize, cancellationToken);
            if (webp is null)
            {
                return error;
            }

            image = webp;
        }

        var businessName = await dbContext.Businesses.Where(b => b.Id == businessId).Select(b => b.Name)
            .FirstOrDefaultAsync(cancellationToken);
        if (businessName is null)
        {
            return "Fant ikke bedriften.";
        }

        var cleanPage = page is { Length: <= 200 } && page.StartsWith("/panel") ? page : null;
        var feedback = new Feedback
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            FromEmail = fromEmail,
            Text = clean,
            Screenshot = image,
            Page = cleanPage,
            CreatedUtc = nowUtc
        };
        dbContext.Feedbacks.Add(feedback);
        await dbContext.SaveChangesAsync(cancellationToken);

        // The message is saved either way; a failed e-mail only shows in /admin
        try
        {
            var body = $"Tilbakemelding fra {businessName} ({fromEmail})" +
                       (cleanPage is null ? "" : $", sendt fra {cleanPage}") + ":\n\n" +
                       $"{clean}\n\n" +
                       (image is null ? "" : "Med skjermbilde (se i admin).\n") +
                       $"Admin: {webBaseUrl}/admin/tilbakemeldinger\n";
            await emailService.SendAsync(inbox, $"Tilbakemelding: {businessName}", body, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not e-mail feedback {FeedbackId}", feedback.Id);
        }

        return null;
    }

    public async Task<IReadOnlyList<AdminFeedbackDto>> GetForAdminAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Feedbacks.AsNoTracking()
            .OrderBy(f => f.HandledUtc != null)
            .ThenByDescending(f => f.CreatedUtc)
            .Take(200)
            .Select(f => new AdminFeedbackDto(f.Id, f.BusinessId, f.Business.Name, f.FromEmail, f.Text,
                f.Screenshot != null, f.Page, f.CreatedUtc, f.HandledUtc))
            .ToListAsync(cancellationToken);

    public async Task<byte[]?> GetScreenshotAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Feedbacks.AsNoTracking().Where(f => f.Id == id).Select(f => f.Screenshot)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> SetHandledAsync(Guid id, bool handled, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var feedback = await dbContext.Feedbacks.FindAsync([id], cancellationToken);
        if (feedback is null)
        {
            return false;
        }

        feedback.HandledUtc = handled ? nowUtc : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
