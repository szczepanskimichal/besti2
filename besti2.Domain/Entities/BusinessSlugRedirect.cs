namespace besti2.Domain.Entities;

// An old page address of a business. When the admin gives a firm a shorter address, the old one keeps working:
// bestiapp.no/{OldSlug} sends visitors (and Google) on to the current address with a permanent redirect
public class BusinessSlugRedirect
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public Business Business { get; set; } = null!;
    public string OldSlug { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
}
