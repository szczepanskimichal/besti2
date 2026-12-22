namespace besti2.Application.Proposals;

public static class ProposalRules
{
    public const int MaxNameLength = 200;
    public const int MaxLinkLength = 300;
    public const int MaxContactLength = 256;

    // Requests are deleted this long after they were sent (personvern says so)
    public const int KeepDays = 90;

    // All visitors together: more than this in a day is a script, not salons (the inbox stays readable)
    public const int MaxPerDay = 100;

    public static readonly string[] Sources = ["for-bedrifter", "registrer-bedrift"];
}

// Website = the hidden honeypot field: people never see it, so only a robot fills it in
public record ProposalRequestDto(string? BusinessName, string? Link, string? OrgNumber, string? Contact,
    string? Source, string? Website = null);

public record AdminProposalDto(Guid Id, string BusinessName, string? Link, string? OrgNumber, string Contact,
    string? Source, DateTime CreatedUtc, DateTime? HandledUtc);

public interface IProposalService
{
    // null = saved and e-mailed to BESTI (a robot gets the same answer, but nothing is saved); otherwise the error
    Task<string?> SendAsync(ProposalRequestDto request, DateTime nowUtc, CancellationToken cancellationToken = default);

    // /admin/forslag: open ones first, newest first
    Task<IReadOnlyList<AdminProposalDto>> GetForAdminAsync(CancellationToken cancellationToken = default);

    Task<bool> SetHandledAsync(Guid id, bool handled, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Removes requests older than KeepDays; returns how many
    Task<int> DeleteOldAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
}
