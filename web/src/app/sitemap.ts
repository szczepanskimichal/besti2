import type { MetadataRoute } from "next";
import { getBusinesses } from "@/lib/api";
import { SITE_URL } from "@/lib/site";
import { localPath, MIN_INDEXED_BUSINESSES } from "@/lib/localPages";

// /sitemap.xml: the start page, the info pages and every business page, so Google finds them
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
    const pages: MetadataRoute.Sitemap = [
        { url: SITE_URL, changeFrequency: "daily", priority: 1 },
        { url: `${SITE_URL}/for-bedrifter`, changeFrequency: "monthly", priority: 0.8 },
        { url: `${SITE_URL}/registrer-bedrift`, changeFrequency: "monthly" },
        { url: `${SITE_URL}/aerlig-booking`, changeFrequency: "monthly" },
        { url: `${SITE_URL}/vilkar`, changeFrequency: "yearly" },
        { url: `${SITE_URL}/personvern`, changeFrequency: "yearly" },
    ];

    // The list comes 24 at a time, so read every page. API down: the fixed pages only, not an error
    try {
        // "Frisør i Gjøvik": how many visible businesses each category has in each town
        const local = new Map<string, number>();
        let page = 1;
        let pageCount = 1;
        do {
            const result = await getBusinesses(undefined, undefined, undefined, undefined, undefined, undefined,
                undefined, undefined, undefined, String(page));
            for (const business of result.items) {
                pages.push({ url: `${SITE_URL}/${business.slug}`, changeFrequency: "weekly" });
                const path = localPath(business.category, business.city);
                local.set(path, (local.get(path) ?? 0) + 1);
            }
            pageCount = result.pageCount;
            page++;
        } while (page <= pageCount);
        // Only towns with enough businesses (the thin pages are noindex anyway)
        for (const [path, count] of local) {
            if (count >= MIN_INDEXED_BUSINESSES) {
                pages.push({ url: `${SITE_URL}${path}`, changeFrequency: "weekly", priority: 0.7 });
            }
        }
    } catch {
        // keep the fixed pages
    }

    return pages;
}