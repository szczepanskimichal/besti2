import { DEMO_PAGES } from "@/lib/demoPages";

// Pages we share in posts and DMs. Some apps (Facebook on phones) glue the next line onto a link,
// e.g. /for-bedrifterSpørsmål, so those visitors got "not found"
const SHARED_PAGES = ["for-bedrifter", "registrer-bedrift", ...DEMO_PAGES.map((demo) => demo.slug)]
    .sort((a, b) => b.length - a.length);

// The shared page a glued link was meant for, or null. Only call it for an address that found nothing
export function gluedLinkTarget(slug: string): string | null {
    let path = slug;
    try {
        path = decodeURIComponent(slug);
    } catch {
        // Already decoded, or a broken % sign: use it as it is
    }

    // Longest first, so besti-demo-kursLes goes to besti-demo-kurs and not to a shorter address
    const page = SHARED_PAGES.find((candidate) => path.startsWith(candidate) && path.length > candidate.length);
    if (!page) {
        return null;
    }

    // Only glued words (Spørsmål, Les, ...), never a dash or digits that could be another real address
    return /^\p{L}+$/u.test(path.slice(page.length)) ? page : null;
}
