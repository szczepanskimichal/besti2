using System.Globalization;
using besti2.Application.Businesses;
using besti2.Domain.Enums;

namespace besti2.Application.Admin;

// "Vi setter opp alt for deg": the salon's price list pasted into /admin, one service per line:
//   Herreklipp; 30; 450
//   Farge og klipp; 1 t 30 min; fra 1 290 kr
//   Konsultasjon; 15; etter avtale
// Name, length and price, split by ; | or a tab (a copied spreadsheet row). An empty price or "etter avtale"
// means the price is agreed at the visit. Empty lines and lines starting with # are skipped.
// A line with only a heading and a colon ("Vipper:") puts the services under it in that category
public static class PriceList
{
    public const int MaxServices = 50;

    public const string FromPriceNote = "Fra-pris: endelig pris avtales ved besøket.";

    private static readonly char[] Separators = [';', '|', '\t'];

    // The services, or the first error with its line number (nothing is saved when one line is wrong)
    public static (IReadOnlyList<CreateServiceRequest> Services, string? Error) Parse(string? text)
    {
        var services = new List<CreateServiceRequest>();
        var lines = (text ?? "").Replace("\r", "").Split('\n');
        string? category = null;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var number = i + 1;
            if (line.EndsWith(':') && line.IndexOfAny(Separators) < 0)
            {
                var heading = line.TrimEnd(':').Trim();
                if (heading.Length is 0 or > 60)
                {
                    return ([], $"Linje {number}: kategorien må ha 1–60 tegn (f.eks. «Vipper:»).");
                }

                category = heading;
                continue;
            }

            var parts = line.Split(Separators).Select(p => p.Trim()).ToArray();
            if (parts.Length is < 2 or > 3)
            {
                return ([], $"Linje {number}: skriv navn; minutter; pris (f.eks. «Herreklipp; 30; 450»).");
            }

            var name = parts[0];
            if (name.Length is 0 or > 200)
            {
                return ([], $"Linje {number}: navnet mangler eller er for langt (maks 200 tegn).");
            }

            var minutes = ParseMinutes(parts[1]);
            if (minutes is null or < 5 or > 480 || minutes % 5 != 0)
            {
                return ([], $"Linje {number}: varigheten må være 5–480 minutter og gå opp i 5 (f.eks. 30, 45 eller 1 t 30 min).");
            }

            var priceText = parts.Length == 3 ? parts[2] : "";
            if (IsByAgreement(priceText))
            {
                services.Add(new CreateServiceRequest(name, null, minutes.Value, null, nameof(PriceType.EtterAvtale),
                    Category: category));
            }
            else if (ParsePrice(priceText) is decimal price and >= 0 and <= 1_000_000)
            {
                // "fra 450": the customer sees 450 kr, and the description says it can cost more
                var from = priceText.TrimStart().StartsWith("fra", StringComparison.OrdinalIgnoreCase)
                    ? FromPriceNote
                    : null;
                services.Add(new CreateServiceRequest(name, from, minutes.Value, price, nameof(PriceType.FastPris),
                    Category: category));
            }
            else
            {
                return ([], $"Linje {number}: skriv prisen som et tall (f.eks. 450), eller «etter avtale».");
            }

            if (services.Count > MaxServices)
            {
                return ([], $"Maks {MaxServices} tjenester om gangen.");
            }
        }

        if (services.Count == 0)
        {
            return ([], "Lim inn minst én tjeneste fra prislisten.");
        }

        var twice = services.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        return twice is null ? (services, null) : ([], $"«{twice.Key}» står to ganger i prislisten.");
    }

    // "30", "30 min", "45min", "1 t", "1t 30", "1 t 30 min", "1,5 t", "2 timer"
    private static int? ParseMinutes(string text)
    {
        var t = text.ToLowerInvariant().Replace("minutter", "").Replace("min", "").Replace("timer", "t")
            .Replace("time", "t").Replace(" ", "");
        if (int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var plain))
        {
            return plain;
        }

        var hourMark = t.IndexOf('t');
        if (hourMark <= 0)
        {
            return null;
        }

        var hoursText = t[..hourMark].Replace(',', '.');
        var restText = t[(hourMark + 1)..];
        if (!decimal.TryParse(hoursText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var hours))
        {
            return null;
        }

        var rest = 0;
        if (restText.Length > 0 && !int.TryParse(restText, NumberStyles.None, CultureInfo.InvariantCulture, out rest))
        {
            return null;
        }

        var total = hours * 60 + rest;
        return total == Math.Floor(total) ? (int)total : null;
    }

    private static bool IsByAgreement(string text)
    {
        var t = text.Trim().ToLowerInvariant();
        return t is "" or "-" or "avtale" or "etter avtale" or "pris etter avtale";
    }

    // "450", "450 kr", "kr 450", "450,-", "1 290", "1.290", "fra 450", "399,50"
    private static decimal? ParsePrice(string text)
    {
        var t = text.ToLowerInvariant().Replace("fra", "").Replace("kr", "").Replace("nok", "").Replace(",-", "")
            .Replace(".-", "").Replace(" ", "").Replace(" ", "");
        // A dot before three digits at the end is a thousands mark ("1.290"); a comma is the decimal mark
        if (t.Length > 4 && t[^4] == '.')
        {
            t = t.Remove(t.Length - 4, 1);
        }

        t = t.Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)
            ? price
            : null;
    }
}
