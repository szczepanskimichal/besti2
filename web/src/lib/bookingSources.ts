// "Hvor kommer kundene fra?": the same list as BookingSources.cs in the API, with the names the business sees
export const bookingSourceLabels: Record<string, string> = {
    qr: "QR-plakaten",
    google: "Google",
    instagram: "Instagram",
    facebook: "Facebook",
    epost: "E-post og meldinger",
    tilbud: "Tilbud på e-post",
    besti: "Søk på BESTI",
    venn: "Tips fra en venn",
};

export function isBookingSource(value: string | undefined | null): value is string {
    return !!value && Object.hasOwn(bookingSourceLabels, value);
}

// The business page: the link's ?utm_source= first, otherwise the page the customer came from (only the
// address the browser sends anyway, nothing is stored). undefined = not known
export function bookingSourceFrom(utmSource: string | undefined, referer: string | null, siteUrl: string, slug: string): string | undefined {
    const tagged = utmSource?.trim().toLowerCase();
    if (isBookingSource(tagged)) {
        return tagged;
    }
    let from: URL;
    try {
        from = new URL(referer ?? "");
    } catch {
        return undefined;
    }
    const host = from.hostname.replace(/^www\./, "");
    if (/(^|\.)google\.[a-z.]+$/.test(host)) return "google";
    if (/(^|\.)instagram\.com$/.test(host)) return "instagram";
    if (/(^|\.)(facebook\.com|fb\.com|fb\.me)$/.test(host)) return "facebook";
    // Found on BESTI itself (the search or the front page), not a reload of the same page
    if (host === new URL(siteUrl).hostname.replace(/^www\./, "") && !from.pathname.startsWith(`/${slug}`)) return "besti";
    return undefined;
}
