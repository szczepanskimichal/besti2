// "Velg bakgrunn for siden": BESTI's own backgrounds behind «Tjenester» on a firm's page. value = what the API
// stores (Business.PageThemes), "" = BESTI Classic. The colours are in globals.css ([data-theme="…"]),
// the pictures in public/bg. swatch/ring = the tile and its neon ring in the panel
export type PageTheme = { value: string; label: string; css: string; wallpaper: string; ring: string };

export const pageThemes: PageTheme[] = [
    { value: "", label: "Classic", css: "classic", wallpaper: "/bg/sky-rolig-mobil-800.webp", ring: "#8ff0d6" },
    { value: "Rosa", label: "Rosa", css: "rosa", wallpaper: "/bg/bakgrunn-rosa.webp", ring: "#fcd2e4" },
    { value: "Is", label: "Is", css: "is", wallpaper: "/bg/bakgrunn-is.webp", ring: "#b8e0ff" },
    { value: "Gronn", label: "Grønn", css: "gronn", wallpaper: "/bg/bakgrunn-gronn.webp", ring: "#c4eeac" },
    { value: "Eukalyptus", label: "Eukalyptus", css: "eukalyptus", wallpaper: "/bg/bakgrunn-eukalyptus.webp", ring: "#b4d6d2" },
    { value: "Salvie", label: "Salvie", css: "salvie", wallpaper: "/bg/bakgrunn-salvie.webp", ring: "#9fb38f" },
    { value: "Lin", label: "Lin", css: "lin", wallpaper: "/bg/bakgrunn-lin.webp", ring: "#ddd3c2" },
    { value: "Fersken", label: "Fersken", css: "fersken", wallpaper: "/bg/bakgrunn-fersken.webp", ring: "#f0ccc0" },
    { value: "Solv", label: "Sølv", css: "solv", wallpaper: "/bg/bakgrunn-solv.webp", ring: "#e9edf3" },
];

// The CSS name for data-theme; BESTI Classic (or an unknown value) = "classic"
export function pageThemeCss(value: string | null | undefined): string {
    return pageThemes.find((t) => t.value === (value ?? ""))?.css ?? "classic";
}

export function pageThemeLabel(value: string | null | undefined): string {
    return `BESTI ${pageThemes.find((t) => t.value === (value ?? ""))?.label ?? "Classic"}`;
}
