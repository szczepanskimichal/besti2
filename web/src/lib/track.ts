// Counts a step in the sign-up funnel in Umami (no cookies, nothing about the person; see Analytics.tsx).
// Does nothing when Umami is not loaded (local runs, "Do Not Track", blockers)
type Umami = { track: (event: string, data?: Record<string, string>) => void };

export function track(event: string, data?: Record<string, string>) {
    if (typeof window === "undefined") return;
    const umami = (window as unknown as { umami?: Umami }).umami;
    try {
        umami?.track(event, data);
    } catch {
        // Statistics must never break the page
    }
}
