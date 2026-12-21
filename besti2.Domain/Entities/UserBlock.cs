namespace besti2.Domain.Entities;

// "Blokker" in a BESTI-chat: the blocker no longer sees what the blocked person writes in any BESTI-chat and
// gets no bell for it. The blocked person is not told. Removed when either account is deleted
public class UserBlock
{
    public Guid Id { get; set; }
    public string BlockerUserId { get; set; } = null!;
    public string BlockedUserId { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
}
