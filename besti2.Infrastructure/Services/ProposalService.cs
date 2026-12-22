using System.Net.Mail;
using besti2.Application.Businesses;
using besti2.Application.Common;
using besti2.Application.Email;
using besti2.Application.Proposals;
using besti2.Domain.Entities;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace besti2.Infrastructure.Services;

// "Få et forslag gratis": saved for /admin/forslag and e-mailed to BESTI's inbox at once
public class ProposalService(
    AppDbContext dbContext,
    IEmailService emailService,
    ILogger<ProposalService> logger,
    string inbox = "post@bestiapp.no",
    string webBaseUrl = "http://localhost:3000") : IProposalService
{
    public async Task<string?> SendAsync(ProposalRequestDto request, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        // A robot filled in the hidden field: it looks sent, but nothing is saved or mailed
        if (!string.IsNullOrWhiteSpace(request.Website))
        {
            return null;
        }

        var name = request.BusinessName?.Trim() ?? "";
        if (name.Length == 0)
        {
            return "Skriv navnet på bedriften.";
        }

        if (name.Length > ProposalRules.MaxNameLength)
        {
            return $"Navnet kan være maks {ProposalRules.MaxNameLength} tegn.";
        }

        var contact = request.Contact?.Trim() ?? "";
        if (contact.Length == 0 || contact.Length > ProposalRules.MaxContactLength
                                || !(IsEmail(contact) || PhoneNumber.IsValid(contact) || IsInstagram(contact)))
        {
            return "Skriv Instagram (f.eks. @salongen), telefon eller e-post, så vi kan sende dere lenken.";
        }

        var link = request.Link?.Trim() ?? "";
        if (link.Length > ProposalRules.MaxLinkLength)
        {
            return $"Lenken kan være maks {ProposalRules.MaxLinkLength} tegn.";
        }

        var orgNumber = request.OrgNumber?.Replace(" ", "") ?? "";
        if (orgNumber != "" && !OrgNumber.IsValid(orgNumber))
        {
            return "Organisasjonsnummeret ser ikke riktig ut. Sjekk det, eller la feltet stå tomt.";
        }

        var since = nowUtc.AddDays(-1);
        var recent = dbContext.ProposalRequests.Where(p => p.CreatedUtc > since);
        if (await recent.CountAsync(cancellationToken) >= ProposalRules.MaxPerDay)
        {
            return "Vi får mange forespørsler akkurat nå. Skriv til post@bestiapp.no, så svarer vi i dag.";
        }

        // The same business pressed twice: one is enough
        if (await recent.AnyAsync(p => p.Contact == contact && p.BusinessName == name, cancellationToken))
        {
            return null;
        }

        var proposal = new ProposalRequest
        {
            Id = Guid.NewGuid(),
            BusinessName = name,
            Link = link == "" ? null : link,
            OrgNumber = orgNumber == "" ? null : orgNumber,
            Contact = contact,
            Source = ProposalRules.Sources.Contains(request.Source) ? request.Source : null,
            CreatedUtc = nowUtc
        };
        dbContext.ProposalRequests.Add(proposal);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Saved either way; a failed e-mail only shows in /admin/forslag
        try
        {
            var body = $"{name} vil ha et forslag til bookingside.\n\n" +
                       $"Instagram/nettside: {proposal.Link ?? "-"}\n" +
                       $"Org.nr.: {proposal.OrgNumber ?? "-"}\n" +
                       $"Kontakt: {contact}\n" +
                       $"Sendt fra: {proposal.Source ?? "-"}\n\n" +
                       $"Admin: {webBaseUrl}/admin/forslag\n";
            await emailService.SendAsync(inbox, $"Forslag ønskes: {name}", body, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not e-mail proposal request {ProposalId}", proposal.Id);
        }

        return null;
    }

    public async Task<IReadOnlyList<AdminProposalDto>> GetForAdminAsync(CancellationToken cancellationToken = default) =>
        await dbContext.ProposalRequests.AsNoTracking()
            .OrderBy(p => p.HandledUtc != null)
            .ThenByDescending(p => p.CreatedUtc)
            .Take(200)
            .Select(p => new AdminProposalDto(p.Id, p.BusinessName, p.Link, p.OrgNumber, p.Contact, p.Source,
                p.CreatedUtc, p.HandledUtc))
            .ToListAsync(cancellationToken);

    public async Task<bool> SetHandledAsync(Guid id, bool handled, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var proposal = await dbContext.ProposalRequests.FindAsync([id], cancellationToken);
        if (proposal is null)
        {
            return false;
        }

        proposal.HandledUtc = handled ? nowUtc : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> DeleteOldAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var before = nowUtc.AddDays(-ProposalRules.KeepDays);
        var old = await dbContext.ProposalRequests.Where(p => p.CreatedUtc < before).Take(1000)
            .ToListAsync(cancellationToken);
        dbContext.ProposalRequests.RemoveRange(old);
        await dbContext.SaveChangesAsync(cancellationToken);
        return old.Count;
    }

    // "@salongen", "salongen" is too loose; "@salongen" or an instagram.com link is clear enough to send a DM
    private static bool IsInstagram(string value) =>
        InstagramHandle.IsMatch(value)
        || (value.Contains("instagram.com/", StringComparison.OrdinalIgnoreCase) && !value.Contains(' '));

    private static readonly System.Text.RegularExpressions.Regex InstagramHandle =
        new(@"^@[A-Za-z0-9._]{2,30}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    private static bool IsEmail(string value) =>
        value.Contains('@') && !value.Contains(' ') && MailAddress.TryCreate(value, out var address)
        && address.Address == value && address.Host.Contains('.');
}
