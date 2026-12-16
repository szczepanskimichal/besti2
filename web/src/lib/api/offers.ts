import type {OfferConsent} from "@/lib/types";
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
