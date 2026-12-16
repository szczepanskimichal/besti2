using System.Globalization;
using System.Text.RegularExpressions;

namespace besti2.Application.Customers;

// "Flytt til BESTI på én kveld": the date and time of a coming visit, as the old system wrote them.
// The date column may hold the time too ("17.12.2026 10:30", "2026-12-17T10:30")
public static partial class ImportedAppointment
{
    private static readonly string[] DateFormats =
    [
        "d.M.yyyy", "d.M.yy", "yyyy-M-d", "d/M/yyyy", "d/M/yy", "d-M-yyyy", "yyyy.M.d", "yyyyMMdd"
    ];

    // null = no visit on this row (both empty); Error = a date or time BESTI cannot read
    public static (DateOnly Date, TimeOnly Time)? Parse(string? dateText, string? timeText, out string? error)
    {
        error = null;
        var date = (dateText ?? "").Trim();
        var time = (timeText ?? "").Trim();
        if (date.Length == 0 && time.Length == 0)
        {
            return null;
        }

        // Time written in the date column
        var parts = date.Split([' ', 'T'], 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2)
        {
            date = parts[0];
            if (time.Length == 0)
            {
                time = parts[1];
            }
        }

        if (!DateOnly.TryParseExact(date, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var day))
        {
            error = date.Length == 0 ? "Mangler dato for timen." : $"Forstår ikke datoen «{Shorten(date)}».";
            return null;
        }

        if (ParseTime(time) is not TimeOnly clock)
        {
            error = time.Length == 0 ? "Mangler klokkeslett for timen." : $"Forstår ikke klokkeslettet «{Shorten(time)}».";
            return null;
        }

        return (day, clock);
    }

    // "10:30", "10.30", "kl. 10:30", "10:30:00", "1030", "9"
    public static TimeOnly? ParseTime(string text)
    {
        var match = TimePattern().Match(text.Trim().ToLowerInvariant());
        if (!match.Success)
        {
            return null;
        }

        var hour = int.Parse(match.Groups["h"].Value, CultureInfo.InvariantCulture);
        var minute = match.Groups["m"].Success ? int.Parse(match.Groups["m"].Value, CultureInfo.InvariantCulture) : 0;
        return hour is >= 0 and <= 23 && minute is >= 0 and <= 59 ? new TimeOnly(hour, minute) : null;
    }

    // Names are compared without case and extra spaces ("Dameklipp " = "dameklipp")
    public static string Key(string? name) =>
        string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();

    private static string Shorten(string text) => text.Length > 30 ? text[..30] + "…" : text;

    [GeneratedRegex(@"^(kl\.?\s*)?(?<h>\d{1,2})(?:[:.]?(?<m>\d{2}))?(?::\d{2})?$")]
    private static partial Regex TimePattern();
}
