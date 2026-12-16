import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { getBusinesses, getCities } from "@/lib/api";
import { getCategoryLabel } from "@/lib/categories";
import { categoryFromSlug, citySlug, localPath, localTitle, MIN_INDEXED_BUSINESSES } from "@/lib/localPages";
import type { BusinessListItem } from "@/lib/types";
import BusinessCard from "@/components/BusinessCard/BusinessCard";
import home from "../../page.module.css";
import styles from "./page.module.css";

type Props = { params: Promise<{ slug: string; by: string }> };

// At most 4 pages of 24: more than enough for one category in one town
const MAX_PAGES = 4;

async function load(slug: string, by: string) {
    const category = categoryFromSlug(slug);
    if (!category || !/^[a-z0-9-]{1,60}$/.test(by)) {
        return null;
    }
    const city = (await getCities().catch(() => [] as string[])).find((c) => citySlug(c) === by);
    if (!city) {
        return null;
    }
    const businesses: BusinessListItem[] = [];
    for (let page = 1; page <= MAX_PAGES; page++) {
        const result = await getBusinesses(category, city, undefined, undefined, undefined, undefined, undefined,
            undefined, undefined, String(page));
        businesses.push(...result.items);
        if (page >= result.pageCount) {
            break;
        }
    }
    return { category, city, businesses };
}

export async function generateMetadata({ params }: Props): Promise<Metadata> {
    const { slug, by } = await params;
    const data = await load(slug, by);
    if (!data) {
        return { title: "Fant ikke siden" };
    }
    const title = `${localTitle(data.category, data.city)} – bestill time på nett`;
    const description = `Finn ${getCategoryLabel(data.category).toLowerCase()} i ${data.city}. Se ledige tider, priser ` +
        "og vurderinger, og bestill time på nett med BESTI.";
    return {
        title,
        description,
        alternates: { canonical: localPath(data.category, data.city) },
        // A page with only one business stays out of Google until there are more
        ...(data.businesses.length < MIN_INDEXED_BUSINESSES ? { robots: { index: false, follow: true } } : {}),
        openGraph: { title, description },
    };
}

// "Frisør i Gjøvik": every visible business of one category in one town
export default async function LocalPage({ params }: Props) {
    const { slug, by } = await params;
    const data = await load(slug, by);
    if (!data) {
        notFound();
    }
    const { category, city, businesses } = data;
    const label = getCategoryLabel(category).toLowerCase();

    return (
        <main className={home.main}>
            <nav className={styles.crumbs} aria-label="Du er her">
                <Link href="/">BESTI</Link> › <Link href={`/?${new URLSearchParams({ city })}`}>{city}</Link> ›{" "}
                <span>{getCategoryLabel(category)}</span>
            </nav>
            <h1 className={styles.title}>{localTitle(category, city)}</h1>
            <p className={styles.intro}>
                {businesses.length === 0
                    ? `Det er ingen ${label} i ${city} på BESTI ennå.`
                    : `${businesses.length === 1 ? "Én bedrift" : `${businesses.length} bedrifter`} innen ${label} i ${city} ` +
                      "tar imot bestillinger på BESTI. Se ledige tider, priser og vurderinger, og bestill time på nett. " +
                      "Du betaler hos bedriften som vanlig."}
            </p>
            {businesses.length > 0 ? (
                <ul className={home.grid}>
                    {businesses.map((business) => (
                        <li key={business.id}><BusinessCard business={business}/></li>
                    ))}
                </ul>
            ) : (
                <p className={styles.empty}>
                    <Link href="/">Søk i hele Norge</Link>
                </p>
            )}
            <aside className={styles.owner}>
                <p>Driver du innen {label} i {city}?</p>
                <Link href="/for-bedrifter">Se hva BESTI gjør for bedriften din</Link>
            </aside>
        </main>
    );
}
