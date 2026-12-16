namespace besti2.Application.Feedbacks;

public static class FeedbackRules
{
    public const int MaxTextLength = 2000;

    // A business can send this many a day (stops a stuck button or a script from filling the inbox)
    public const int MaxPerDay = 10;
}

// /admin: open ones first, newest first
public record AdminFeedbackDto(Guid Id, Guid BusinessId, string BusinessName, string FromEmail, string Text,
    bool HasScreenshot, string? Page, DateTime CreatedUtc, DateTime? HandledUtc);

public interface IFeedbackService
{
    // null = saved and e-mailed to BESTI; otherwise the error for the owner
    Task<string?> SendAsync(Guid businessId, string fromEmail, string? text, string? page, Stream? screenshot,
        long screenshotLength, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminFeedbackDto>> GetForAdminAsync(CancellationToken cancellationToken = default);

    // The WebP bytes; null = none
    Task<byte[]?> GetScreenshotAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> SetHandledAsync(Guid id, bool handled, DateTime nowUtc, CancellationToken cancellationToken = default);
}
