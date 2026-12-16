import { getFreeDays, getPanelBusiness, getPanelQr } from "@/lib/api";
import { formatTime, shiftDay, todayInOslo } from "@/lib/format";
import { SITE_URL } from "@/lib/site";
import type { BusinessDetails, Service } from "@/lib/types";

// "Ledig i dag": the free times of one service today (or tomorrow), for a 1080x1920 Instagram story picture.
// Shared by the panel page (the preview and the choices) and the picture itself, so both show the same

// Up to 12 times fit on the picture (3 in a row); the rest is "+ N flere"
export const MAX_TIMES = 12;

export type StoryDay = "idag" | "imorgen";

export type StoryData = {
    business: BusinessDetails;
    service: Service;
    day: StoryDay;
    date: string; // yyyy-mm-dd in Oslo
    times: string[]; // "10:30", every free start time once, soonest first
    link: string; // bestiapp.no/slug, as shown on the picture
    qr: string; // PNG data URL of the QR code to the page
};

export function parseDay(value: string | undefined): StoryDay {
    return value === "imorgen" ? "imorgen" : "idag";
}

// null = not logged in as a business; service null = the business has no services yet
export async function loadStory(token: string, serviceId: string | undefined, day: StoryDay):
    Promise<{ business: BusinessDetails; data: StoryData | null } | null> {
    const [business, qr] = await Promise.all([getPanelBusiness(token), getPanelQr(token, "png")]);
    if (!business || !qr) {
        return null;
    }
    const service = business.services.find((s) => s.id === serviceId) ?? business.services[0];
    if (!service) {
        return { business, data: null };
    }

    const date = day === "imorgen" ? shiftDay(todayInOslo(), 1) : todayInOslo();
    // Hidden or suspended pages have no free times for customers: then nothing to share
    const days = await getFreeDays(service.id, undefined, date, 1, 1, 1).catch(() => null);
    const slots = days?.find((d) => d.date === date)?.slots ?? [];
    // The same time with two employees is one time for the customer
    const times = [...new Set(slots.map((s) => s.startUtc))].sort().map((utc) => formatTime(utc));
    const link = `${SITE_URL}/${business.slug}`.replace(/^https?:\/\//, "");
    return { business, data: { business, service, day, date, times, link, qr } };
}
