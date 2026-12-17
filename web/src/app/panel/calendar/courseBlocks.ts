import { osloDay } from "@/lib/format";
import type { PanelBooking } from "@/lib/types";

const DAY_MS = 24 * 60 * 60 * 1000;

// Kurs: every place on a course date is its own booking, but the calendar shows one block per date and day
// ("5 av 8 påmeldt") instead of eight visits side by side. A course over several days gets a block on each day
export function courseBlocks(bookings: PanelBooking[], first: string, last: string): PanelBooking[] {
    const normal = bookings.filter((b) => !b.courseDateId);
    const byDate = new Map<string, PanelBooking[]>();
    for (const booking of bookings.filter((b) => b.courseDateId)) {
        byDate.set(booking.courseDateId!, [...(byDate.get(booking.courseDateId!) ?? []), booking]);
    }
    const blocks: PanelBooking[] = [];
    for (const places of byDate.values()) {
        const place = places[0];
        const days = Math.max(place.courseDays, 1);
        // Each day has the hours of the first day (the course ends on the last day at the same time)
        const dayLength = Date.parse(place.endUtc) - (days - 1) * DAY_MS - Date.parse(place.startUtc);
        for (let i = 0; i < days; i++) {
            const start = Date.parse(place.startUtc) + i * DAY_MS;
            const startUtc = new Date(start).toISOString();
            if (osloDay(startUtc) < first || osloDay(startUtc) > last) {
                continue;
            }
            blocks.push({
                ...place,
                startUtc,
                endUtc: new Date(start + dayLength).toISOString(),
                customerName: `${places.length} av ${place.courseCapacity} påmeldt`,
                // Lilac while someone still waits for "Bekreft" (the places are confirmed on the course page)
                status: places.some((p) => p.status === "Venter") ? "Venter" : "Bekreftet",
            });
        }
    }
    return [...normal, ...blocks].sort((a, b) => a.startUtc.localeCompare(b.startUtc));
}
