namespace besti2.Application.Reports;

public static class ReportRules
{
    public const int MaxDetailsLength = 500;

    // One person can report this many times a day (stops a stuck button or a script from filling the inbox)
    public const int MaxPerDay = 10;

    // Handled reports are deleted after this many days (they hold copies of private messages)
    public const int KeepHandledDays = 180;

    // The reasons the web form offers, with the text BESTI reads in the e-mail and in /admin
    public static readonly IReadOnlyDictionary<string, string> Reasons = new Dictionary<string, string>
    {
        ["trakassering"] = "Trakassering eller hets",
        ["upassende"] = "Upassende eller seksuelt innhold",
        ["spam"] = "Spam eller svindel",
        ["personopplysninger"] = "Deler personopplysninger",
        ["falsk"] = "Falsk eller misvisende",
        ["annet"] = "Annet"
    };
}

// Kind: "vurdering", "melding" or "sammen"
public record ReportRequest(string? Kind, Guid TargetId, string? Reason, string? Details);

public record BlockRequest(Guid MessageId);

// /admin: open ones first, newest first. Link = where the content can be seen (public reviews only)
public record AdminReportDto(
    Guid Id,
    string Kind,
    string Reason,
    string? Details,
    string ContentText,
    string AuthorLabel,
    string ReporterEmail,
    string? BusinessName,
    string? Link,
    DateTime CreatedUtc,
    DateTime? HandledUtc,
    DateTime? ContentRemovedUtc);

public enum BlockOutcome { Done, NotFound, Invalid }

public interface IReportService
{
    // A customer (panelBusinessId null) or a business owner from the panel reports something they can see.
    // null = saved and e-mailed to BESTI; otherwise the error for the reporter
    Task<string?> ReportAsync(string reporterUserId, string reporterEmail, Guid? panelBusinessId,
        ReportRequest request, DateTime nowUtc, CancellationToken cancellationToken = default);

    // "Blokker" the person who wrote this BESTI-chat line (the viewer must be in that chat)
    Task<BlockOutcome> BlockAsync(string userId, Guid inviteMessageId, DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task<bool> UnblockAsync(string userId, Guid blockId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdminReportDto>> GetForAdminAsync(CancellationToken cancellationToken = default);

    Task<bool> SetHandledAsync(Guid id, bool handled, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Hides the review or deletes the message, and marks every open report about it as handled
    Task<bool> RemoveContentAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task<int> DeleteOldAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
}
