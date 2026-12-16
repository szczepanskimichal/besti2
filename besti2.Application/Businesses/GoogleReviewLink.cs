namespace besti2.Application.Businesses;

// "Google-vurderingslenke": only real Google review or map links, so the button can never send customers
// to another site. Accepted: g.page/..., search.google.com/local/writereview..., google.com/maps... (also .no)
public static class GoogleReviewLink
{
    public const int MaxLength = 300;

    // null = no link; "" = not a Google review link; otherwise the https address to save
    public static string? Clean(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var text = input.Trim();
        if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            text = "https://" + text;
        }

        if (text.Length > MaxLength || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
                                    || uri.Scheme is not ("http" or "https"))
        {
            return "";
        }

        var host = uri.Host.ToLowerInvariant();
        var path = uri.AbsolutePath.ToLowerInvariant();
        var ok = host == "g.page"
                 || (host == "search.google.com" && path.StartsWith("/local/writereview"))
                 || (host is "google.com" or "www.google.com" or "google.no" or "www.google.no"
                     && path.StartsWith("/maps"));
        if (!ok)
        {
            return "";
        }

        // Always https, and without anything after # (never needed for the review page)
        return new UriBuilder(uri) { Scheme = "https", Port = -1, Fragment = "" }.Uri.ToString();
    }
}
