import type {BookingChat, UnreadMessages} from "@/lib/types";
import {API_URL, UPLOAD_TIMEOUT_MS, apiFetch, safeFetch, toResult, type ApiResult} from "./client";
// "Meldinger" on a visit: the customer (Min BESTI) and the business (panel) write about one booking

// null = not this customer's visit (or logged out)
export async function getMyBookingChat(token: string, bookingId: string): Promise<BookingChat | null> {
    const res = await apiFetch(`/api/me/bookings/${encodeURIComponent(bookingId)}/messages`, { token });
    return res.ok ? res.json() : null;
}

export async function getPanelBookingChat(token: string, bookingId: string): Promise<BookingChat | null> {
    const res = await apiFetch(`/api/panel/bookings/${encodeURIComponent(bookingId)}/messages`, { token });
    return res.ok ? res.json() : null;
}

// side = "me" for the customer, "panel" for the business; photo is optional
export async function sendBookingMessage(token: string, side: "me" | "panel", bookingId: string, text: string,
                                         photo: File | null): Promise<ApiResult> {
    const body = new FormData();
    body.append("text", text);
    if (photo) body.append("file", photo);
    // Not apiFetch: FormData sets its own Content-Type (with the file boundary)
    const res = await safeFetch(`${API_URL}/api/${side}/bookings/${encodeURIComponent(bookingId)}/messages`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` },
        body,
        cache: "no-store",
        signal: AbortSignal.timeout(UPLOAD_TIMEOUT_MS),
    });
    return toResult(res, "Kunne ikke sende meldingen. Prøv igjen.");
}

// Unread per visit; an empty map rather than a broken page
export async function getUnreadMessages(token: string, side: "me" | "panel"): Promise<Map<string, number>> {
    const res = await apiFetch(`/api/${side}/messages/unread`, { token });
    const list: UnreadMessages[] = res.ok ? await res.json() : [];
    return new Map(list.map((u) => [u.bookingId, u.count]));
}
