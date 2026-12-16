namespace besti2.Application.Bookings;

// "Hvor kommer kundene fra?": the only sources BESTI saves on a booking. The links in "Del og få kunder" carry
// ?utm_source= (qr, google, instagram, facebook, epost), offers carry "tilbud", and the business page adds
// google, instagram, facebook or besti from the page the customer came from. Nothing is stored in the browser
public static class BookingSources
{
    public static readonly string[] All = ["qr", "google", "instagram", "facebook", "epost", "tilbud", "besti", "venn"];

    // null when empty or unknown
    public static string? Clean(string? value)
    {
        var source = value?.Trim().ToLowerInvariant();
        return All.FirstOrDefault(s => s == source);
    }
}
