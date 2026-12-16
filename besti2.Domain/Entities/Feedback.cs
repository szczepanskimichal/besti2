namespace besti2.Domain.Entities;

// "Gi oss tilbakemelding": a business tells BESTI what is missing or does not work, from the panel.
// The optional screenshot is kept here (not in the public image storage): it can show customers' names
public class Feedback
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;

    // Who wrote it (the login e-mail), so BESTI can answer
    public string FromEmail { get; set; } = null!;
    public string Text { get; set; } = null!;

    // WebP, made smaller on upload; null = no screenshot
    public byte[]? Screenshot { get; set; }

    // The panel page it was sent from, e.g. /panel/tjenester (helps to understand the message)
    public string? Page { get; set; }

    public DateTime CreatedUtc { get; set; }

    // BESTI marked it as handled in /admin
    public DateTime? HandledUtc { get; set; }
}
