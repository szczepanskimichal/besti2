using System.Globalization;
using besti2.Application.Bookings;
using besti2.Application.Email;
using besti2.Application.Offers;
using besti2.Domain.Entities;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

// webBaseUrl = address of the Next.js site, for the booking link and the "Meld meg av" link
public class OfferService(AppDbContext dbContext, IEmailService emailService, string webBaseUrl = "http://localhost:3000")
    : IOfferService
{
    private static readonly CultureInfo Norwegian = new("nb-NO");

    public async Task<OfferPanelDto> GetPanelAsync(Guid businessId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var business = await dbContext.Businesses.AsNoTracking().FirstAsync(b => b.Id == businessId, cancellationToken);
        var subscribers = await dbContext.OfferConsents.CountAsync(c => c.BusinessId == businessId, cancellationToken);
        var sentThisMonth = await SentThisMonthAsync(businessId, nowUtc, cancellationToken);
        var history = await dbContext.OfferCampaigns.AsNoTracking()
            .Where(c => c.BusinessId == businessId)
            .OrderByDescending(c => c.CreatedUtc)
            .Take(12)
            .Select(c => new OfferSentDto(c.Id, c.Title, c.Text, c.ValidUntil, c.CreatedUtc, c.Recipients))
            .ToListAsync(cancellationToken);
        var blocked = Blocked(business, subscribers, sentThisMonth);
        return new OfferPanelDto(subscribers, sentThisMonth, OfferRules.MaxPerMonth, blocked is null, blocked, history);
    }

    public async Task<SendOfferResult> SendAsync(Guid businessId, SendOfferRequest request, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var title = request.Title?.Trim() ?? "";
        var text = request.Text?.Trim().Replace("\r", "") ?? "";
        if (title.Length is < 3 or > OfferRules.TitleMax)
        {
            return Error($"Skriv en overskrift på 3–{OfferRules.TitleMax} tegn.");
        }

        if (text.Length is < 10 or > OfferRules.TextMax)
        {
            return Error($"Skriv hva tilbudet gjelder (10–{OfferRules.TextMax} tegn).");
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(nowUtc, SlotCalculator.Oslo));
        if (request.ValidUntil is DateOnly until && (until < today || until > today.AddDays(OfferRules.MaxDaysValid)))
        {
            return Error($"«Gjelder til» må være fra i dag og høyst {OfferRules.MaxDaysValid} dager frem.");
        }

        var business = await dbContext.Businesses.FirstAsync(b => b.Id == businessId, cancellationToken);
        var consents = await dbContext.OfferConsents.AsNoTracking()
            .Where(c => c.BusinessId == businessId)
            .Join(dbContext.Users.Where(u => u.Email != null), c => c.UserId, u => u.Id,
                (c, u) => new { u.Email, c.UnsubscribeToken })
            .ToListAsync(cancellationToken);
        var blocked = Blocked(business, consents.Count, await SentThisMonthAsync(businessId, nowUtc, cancellationToken));
        if (blocked is not null)
        {
            return Error(blocked);
        }

        // Saved first: a second press while the mails are queued counts against the limit
        dbContext.OfferCampaigns.Add(new OfferCampaign
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Title = title,
            Text = text,
            ValidUntil = request.ValidUntil,
            CreatedUtc = nowUtc,
            Recipients = consents.Count
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        var subject = $"Tilbud fra {business.Name}: {title}";
        foreach (var consent in consents)
        {
            await emailService.SendAsync(consent.Email!, subject, Body(business, title, text, request.ValidUntil,
                consent.UnsubscribeToken), CancellationToken.None);
        }

        return new SendOfferResult(consents.Count, null);
    }

    // Markedsføringsloven: who it is from (name and address) and how to say no, in every e-mail
    private string Body(Business business, string title, string text, DateOnly? validUntil, string unsubscribeToken) =>
        $"{title}\n\n" +
        $"{text}\n\n" +
        (validUntil is DateOnly until ? $"Gjelder til og med {until.ToString("d. MMMM yyyy", Norwegian)}.\n\n" : "") +
        $"Bestill time: {webBaseUrl}/{business.Slug}?utm_source=tilbud\n\n" +
        $"Hilsen {business.Name}\n{business.Address}, {business.PostalCode} {business.City}\n\n" +
        $"Du får denne e-posten fordi du har sagt ja til tilbud fra {business.Name} på BESTI. " +
        $"Meld deg av her: {webBaseUrl}/tilbud/avmeld?kode={Uri.EscapeDataString(unsubscribeToken)}";

    private static string? Blocked(Business business, int subscribers, int sentThisMonth) =>
        business.IsDemo || business.IsHidden || business.SuspendedUtc is not null
            ? "Siden må være synlig for kundene før du kan sende tilbud."
            : subscribers == 0
                ? "Ingen kunder har sagt ja til tilbud ennå. De kan krysse av for det når de bestiller."
                : sentThisMonth >= OfferRules.MaxPerMonth
                    ? $"Du har sendt {OfferRules.MaxPerMonth} tilbud denne måneden. Kundene har fått løfte om høyst " +
                      $"{OfferRules.MaxPerMonth} i måneden, så neste kan sendes fra den 1."
                    : null;

    // Calendar month in Oslo
    private Task<int> SentThisMonthAsync(Guid businessId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var oslo = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, SlotCalculator.Oslo);
        var monthStartUtc = SlotCalculator.ToUtc(new DateOnly(oslo.Year, oslo.Month, 1), TimeOnly.MinValue);
        return dbContext.OfferCampaigns.CountAsync(c => c.BusinessId == businessId && c.CreatedUtc >= monthStartUtc,
            cancellationToken);
    }

    private static SendOfferResult Error(string message) => new(null, message);
}
