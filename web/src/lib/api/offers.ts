import type {OfferConsent, OfferPanel} from "@/lib/types";
import {apiFetch, toResult, type ApiResult} from "./client";
// "Tilbud": the customer's yes to offers by e-mail from a business, and "Meld meg av" from an offer

// null = not logged in
export async function getMyOfferConsents(token: string): Promise<OfferConsent[] | null> {
    const res = await apiFetch("/api/me/offers", { token });
    if (res.status === 401 || res.status === 403) {
        return null;
    }
    if (!res.ok) {
        throw new Error(`Kunne ikke hente tilbud (${res.status})`);
    }
    return res.json();
}

// The booking form only needs to know if the box is needed; false rather than a broken page
export async function hasOfferConsent(token: string, businessId: string): Promise<boolean> {
    const res = await apiFetch(`/api/me/offers/${encodeURIComponent(businessId)}`, { token });
    return res.ok ? Boolean((await res.json()).consent) : false;
}

export async function setOfferConsent(token: string, businessId: string, on: boolean): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/me/offers/${encodeURIComponent(businessId)}`,
        { method: on ? "PUT" : "DELETE", token }));
}

// The "Meld meg av" link: the business's name, or null when the link is unknown or already used
export async function getOfferUnsubscribe(code: string): Promise<string | null> {
    const res = await apiFetch(`/api/offers/unsubscribe/${encodeURIComponent(code)}`, { forwardIp: true });
    return res.ok ? (await res.json()).businessName : null;
}

export async function unsubscribeOffers(code: string): Promise<boolean> {
    const res = await apiFetch(`/api/offers/unsubscribe/${encodeURIComponent(code)}`, { method: "POST", forwardIp: true });
    return res.ok;
}

// Panel → Tilbud. null = not a business (or logged out)
export async function getPanelOffers(token: string): Promise<OfferPanel | null> {
    const res = await apiFetch("/api/panel/offers", { token });
    if (res.status === 401 || res.status === 403) {
        return null;
    }
    if (!res.ok) {
        throw new Error(`Kunne ikke hente tilbud (${res.status})`);
    }
    return res.json();
}

// How many customers got it, or the API's message
export async function sendOffer(token: string, offer: { title: string; text: string; validUntil: string | null }): Promise<{ ok: true; sent: number } | { ok: false; message: string }> {
    const res = await apiFetch("/api/panel/offers", { method: "POST", token, body: offer });
    const body = await res.json().catch(() => null);
    return res.ok
        ? { ok: true, sent: Number(body?.sent ?? 0) }
        : { ok: false, message: body?.message ?? "Kunne ikke sende tilbudet. Prøv igjen." };
}
