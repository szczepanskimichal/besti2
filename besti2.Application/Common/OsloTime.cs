using System.Globalization;
using besti2.Application.Bookings;

namespace besti2.Application.Common;

public static class OsloTime
{
    private static readonly CultureInfo Norwegian = new("nb-NO");

    // "torsdag 22. oktober kl. 10:00"
    public static string Format(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, SlotCalculator.Oslo).ToString("dddd d. MMMM 'kl.' HH:mm", Norwegian);

    // Kurs: "lørdag 20. februar kl. 10:00–15:00", or over several days
    // "lørdag 20. februar – søndag 21. februar, kl. 10:00–15:00 hver dag"
    public static string FormatCourse(DateTime startUtc, DateTime endUtc)
    {
        var start = TimeZoneInfo.ConvertTimeFromUtc(startUtc, SlotCalculator.Oslo);
        var end = TimeZoneInfo.ConvertTimeFromUtc(endUtc, SlotCalculator.Oslo);
        return start.Date == end.Date
            ? $"{start.ToString("dddd d. MMMM 'kl.' HH:mm", Norwegian)}–{end:HH:mm}"
            : $"{start.ToString("dddd d. MMMM", Norwegian)} – {end.ToString("dddd d. MMMM", Norwegian)}, " +
              $"kl. {start:HH:mm}–{end:HH:mm} hver dag";
    }

    // The time of a visit in e-mails: a place on a kurs shows all its days
    public static string FormatVisit(DateTime startUtc, DateTime endUtc, bool course) =>
        course ? FormatCourse(startUtc, endUtc) : Format(startUtc);
}
