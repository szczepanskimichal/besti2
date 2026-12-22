namespace besti2.Domain.Entities;

// "Få et forslag gratis": a business asks BESTI to make its page (from Instagram or the website) and send a link.
// No account and no form to fill in for them; BESTI sets the page up in /admin. Deleted after 90 days
public class ProposalRequest
{
    public Guid Id { get; set; }

    public string BusinessName { get; set; } = null!;

    // Instagram or the website, where BESTI finds the photos and the services (optional)
    public string? Link { get; set; }

    // 9 digits (optional)
    public string? OrgNumber { get; set; }

    // E-mail or phone: where BESTI sends the link
    public string Contact { get; set; } = null!;

    // Which page it was sent from: for-bedrifter or registrer-bedrift
    public string? Source { get; set; }

    public DateTime CreatedUtc { get; set; }

    // BESTI made the page and sent the link (marked in /admin/forslag)
    public DateTime? HandledUtc { get; set; }
}
