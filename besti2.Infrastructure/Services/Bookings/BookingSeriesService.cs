using System.Text;
using besti2.Application.Bookings;
using besti2.Application.Common;
using besti2.Application.Email;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace besti2.Infrastructure.Services.Bookings;

// "Fast time": the business turns one booking into a series. The new visits are confirmed at once (the business
// agreed them with the customer); times that are taken or blocked are skipped and listed, never double-booked
public class BookingSeriesService(
    AppDbContext dbContext,
    IEmailService emailService,
    ILogger<BookingSeriesService> logger,
    string webBaseUrl = "http://localhost:3000") : IBookingSeriesService
{
    private readonly BookingEmails emails = new(dbContext, emailService, logger, webBaseUrl);
    private readonly BookingNotifier notifier = new(dbContext, logger);
    private static readonly TimeZoneInfo Oslo = SlotCalculator.Oslo;

    public async Task<(SeriesResultDto? Result, string? Error)> MakeAsync(Guid businessId, Guid bookingId, int weeks,
        DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (weeks is < BookingSeriesRules.MinWeeks or > BookingSeriesRules.MaxWeeks)
        {
            return (null, $"Velg mellom {BookingSeriesRules.MinWeeks} og {BookingSeriesRules.MaxWeeks} uker.");
        }

        var first = await dbContext.Bookings
            .Include(b => b.Service).ThenInclude(s => s.Business)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.Service.BusinessId == businessId, cancellationToken);
        if (first is null)
        {
            return (null, "Fant ikke timen.");
        }

        if (first.SeriesId is not null)
        {
            return (null, "Timen er allerede en fast time.");
        }

        if (first.CourseDateId is not null)
        {
            return (null, "En plass på et kurs kan ikke bli fast time.");
        }

        if (first.Status is BookingStatus.Avlyst or BookingStatus.MotteIkke)
        {
            return (null, "En avlyst time kan ikke bli fast time.");
        }

        if (first.Service.IsDeleted)
        {
            return (null, "Tjenesten finnes ikke lenger.");
        }

        var series = new BookingSeries
        {
            Id = Guid.NewGuid(), BusinessId = businessId, WeeksBetween = weeks, CreatedUtc = nowUtc
        };
        dbContext.BookingSeries.Add(series);
        first.SeriesId = series.Id;

        // The same local time each time, also across summer time (10:00 stays 10:00 in Oslo)
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(first.StartUtc, Oslo);
        var length = first.EndUtc - first.StartUtc;
        var lastLocal = localStart.AddMonths(BookingSeriesRules.MonthsAhead);
        var created = new List<Booking>();
        var conflicts = new List<DateTime>();
        for (var local = localStart.AddDays(7 * weeks); local <= lastLocal; local = local.AddDays(7 * weeks))
        {
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Oslo);
            var endUtc = startUtc + length;
            if (startUtc <= nowUtc)
            {
                continue;
            }

            var taken = await dbContext.Bookings.AnyAsync(b => b.EmployeeId == first.EmployeeId
                                                               && b.Status != BookingStatus.Avlyst
                                                               && b.StartUtc < endUtc && b.EndUtc > startUtc,
                            cancellationToken)
                        || created.Any(b => b.StartUtc < endUtc && b.EndUtc > startUtc)
                        || await dbContext.TimeOffs.AnyAsync(t => t.BusinessId == businessId
                                                                  && (t.EmployeeId == null ||
                                                                      t.EmployeeId == first.EmployeeId)
                                                                  && t.StartUtc < endUtc && t.EndUtc > startUtc,
                            cancellationToken);
            if (taken)
            {
                conflicts.Add(startUtc);
                continue;
            }

            created.Add(new Booking
            {
                Id = Guid.NewGuid(),
                ServiceId = first.ServiceId,
                EmployeeId = first.EmployeeId,
                StartUtc = startUtc,
                EndUtc = endUtc,
                CustomerName = first.CustomerName,
                CustomerPhone = first.CustomerPhone,
                CustomerEmail = first.CustomerEmail,
                CustomerUserId = first.CustomerUserId,
                CustomerNote = first.CustomerNote,
                Status = BookingStatus.Bekreftet,
                CreatedUtc = nowUtc,
                NoReminder = first.NoReminder,
                PriceNok = first.PriceNok,
                SeriesId = series.Id
            });
        }

        dbContext.Bookings.AddRange(created);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Someone booked one of the times in the same second: nothing is saved, the business tries again
            return (null, "En av tidene ble nettopp tatt. Prøv igjen.");
        }

        if (created.Count > 0)
        {
            await TellCustomerAsync(first, weeks, created, CancellationToken.None);
        }

        return (new SeriesResultDto(created.Select(b => b.StartUtc).ToList(), conflicts), null);
    }

    // One e-mail and one bell for the whole series, not one per visit
    private async Task TellCustomerAsync(Booking first, int weeks, List<Booking> created,
        CancellationToken cancellationToken)
    {
        var business = first.Service.Business;
        await notifier.NotifyAsync(created[0], toBusiness: false,
            $"Fast time hos {{0}}: hver {weeks}. uke, {created.Count} nye timer", "/min-besti", cancellationToken);
        if (first.CustomerEmail.Length == 0 || first.NoReminder)
        {
            return;
        }

        try
        {
            var body = new StringBuilder()
                .Append($"Hei {first.CustomerName}!\n\n")
                .Append($"{business.Name} har satt opp en fast time for deg: {first.Service.Name} hver {weeks}. uke.\n\n")
                .Append("Disse timene er bekreftet:\n");
            foreach (var booking in created)
            {
                body.Append($"- {OsloTime.Format(booking.StartUtc)}\n");
            }

            body.Append($"\nDu får en påminnelse før hver time. Du kan avbestille én time eller alle i Min BESTI: " +
                        $"{webBaseUrl}/min-besti\n\nHilsen BESTI");
            await emailService.SendAsync(first.CustomerEmail, $"Fast time hos {business.Name}", body.ToString(),
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not send the fixed-time e-mail for booking {BookingId}", first.Id);
        }
    }

    public async Task<int?> StopAsync(Guid businessId, Guid bookingId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var booking = await dbContext.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.Service.BusinessId == businessId, cancellationToken);
        if (booking?.SeriesId is not Guid seriesId)
        {
            return null;
        }

        // This visit and the earlier ones stay; the coming ones after it are cancelled
        var coming = await dbContext.Bookings
            .Where(b => b.SeriesId == seriesId && b.StartUtc > booking.StartUtc && b.StartUtc > nowUtc
                        && b.Status != BookingStatus.Avlyst)
            .OrderBy(b => b.StartUtc)
            .ToListAsync(cancellationToken);
        foreach (var visit in coming)
        {
            visit.Status = BookingStatus.Avlyst;
            visit.NewTimeTokenHash = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (coming.Count > 0)
        {
            await notifier.NotifyAsync(coming[0], toBusiness: false,
                $"{{0}} har avsluttet den faste timen din. {coming.Count} kommende timer er avlyst.", "/min-besti",
                CancellationToken.None);
            await emails.SendStatusAsync(coming[0], coming.Count == 1
                ? null
                : $"Den faste timen er avsluttet. Alle {coming.Count} kommende timer fra denne er avlyst.",
                CancellationToken.None);
        }

        return coming.Count;
    }

    public async Task<SeriesCancelDto?> CancelByCustomerAsync(string customerUserId, Guid bookingId, DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        var booking = await dbContext.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerUserId == customerUserId, cancellationToken);
        if (booking?.SeriesId is not Guid seriesId)
        {
            return null;
        }

        var freeCancelHours = await dbContext.Services.Where(s => s.Id == booking.ServiceId)
            .Select(s => s.Business.FreeCancelHours).FirstAsync(cancellationToken);
        var coming = await dbContext.Bookings
            .Where(b => b.SeriesId == seriesId && b.CustomerUserId == customerUserId && b.StartUtc >= booking.StartUtc
                        && b.StartUtc > nowUtc && b.Status != BookingStatus.Avlyst)
            .OrderBy(b => b.StartUtc)
            .ToListAsync(cancellationToken);

        // The normal rule for each visit: a confirmed one only until the free-cancel deadline
        var tooLate = coming.Where(b => b.Status == BookingStatus.Bekreftet
                                        && nowUtc > b.StartUtc.AddHours(-freeCancelHours)).ToList();
        var cancelled = coming.Except(tooLate).ToList();
        foreach (var visit in cancelled)
        {
            visit.Status = BookingStatus.Avlyst;
            visit.NewTimeTokenHash = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        if (cancelled.Count > 0)
        {
            var note = cancelled.Count == 1 ? null : $"Avbestilte den faste timen: {cancelled.Count} timer";
            await emails.SendCancelledByCustomerAsync(cancelled[0], note, CancellationToken.None);
            await emails.SendCancelReceiptAsync(cancelled[0], cancelled.Count, CancellationToken.None);
            await notifier.NotifyAsync(cancelled[0], toBusiness: true,
                $"{cancelled[0].CustomerName} har avbestilt den faste timen ({cancelled.Count} timer fra " +
                $"{OsloTime.Format(cancelled[0].StartUtc)})",
                BookingNotifier.PanelLink(cancelled[0]), CancellationToken.None);
        }

        return new SeriesCancelDto(cancelled.Count, tooLate.Select(b => b.StartUtc).ToList());
    }
}
