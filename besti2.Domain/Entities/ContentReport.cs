using besti2.Domain.Enums;

namespace besti2.Domain.Entities;

// "Rapporter": a customer or a business tells BESTI that a review or a message is hateful, spam or otherwise
// breaks the rules. Saved for /admin and e-mailed to BESTI at once. The text is copied at the time of the report,
// so BESTI can judge it even if the message is deleted later. Handled reports are removed after 180 days
public class ContentReport
{
    public Guid Id { get; set; }
    public ReportKind Kind { get; set; }

    // The review, booking message or BESTI-chat line
    public Guid TargetId { get; set; }

    // The business the content belongs to (review or visit); null for a BESTI-chat line
    public Guid? BusinessId { get; set; }

    // Who reported it (the login), and the e-mail so BESTI can answer
    public string ReporterUserId { get; set; } = null!;
    public string ReporterEmail { get; set; } = null!;

    // Who wrote the content: the user (null when a business wrote it) and a short label for /admin
    public string? AuthorUserId { get; set; }
    public string AuthorLabel { get; set; } = null!;

    // One of ReportRules.Reasons, plus what the reporter wrote (optional)
    public string Reason { get; set; } = null!;
    public string? Details { get; set; }

    // The reported text as it was (with "[bilde]" when a photo was attached)
    public string ContentText { get; set; } = null!;

    public DateTime CreatedUtc { get; set; }

    // BESTI marked it as handled in /admin; ContentRemovedUtc = BESTI also hid or deleted the content
    public DateTime? HandledUtc { get; set; }
    public DateTime? ContentRemovedUtc { get; set; }
}
