import { categoryGroups, getCategoryLabel } from "@/lib/categories";

// "Frisør i Gjøvik": /{category}/{city} pages for Google. Addresses use plain a-z: Frisor -> frisor,
// PersonligTrener -> personlig-trener, "Gjøvik" -> gjovik, "Mo i Rana" -> mo-i-rana

// Pages with fewer businesses than this stay out of Google (a thin page with one card does more harm than good)
export const MIN_INDEXED_BUSINESSES = 2;

export function categorySlug(category: string): string {
    return category.replace(/([a-z])([A-Z])/g, "$1-$2").toLowerCase();
}

export function citySlug(city: string): string {
    return city.trim().toLowerCase()
        .replace(/æ/g, "ae").replace(/ø/g, "o").replace(/å/g, "a")
        .normalize("NFD").replace(/[̀-ͯ]/g, "")
        .replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");
}

const allCategories = categoryGroups.flatMap((group) => Object.keys(group.categories));

// The category value the API knows (Frisor) from the address part (frisor); undefined = not a category
export function categoryFromSlug(slug: string): string | undefined {
    return allCategories.find((category) => categorySlug(category) === slug);
}

export function localPath(category: string, city: string): string {
    return `/${categorySlug(category)}/${citySlug(city)}`;
}

// "Frisør i Gjøvik"
export function localTitle(category: string, city: string): string {
    return `${getCategoryLabel(category)} i ${city}`;
}
