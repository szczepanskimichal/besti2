import type {BusinessPage, BusinessDetails, BusinessApproval, CourseDate, FreeDay} from "@/lib/types";
import {cache} from "react";
import {apiFetch, toResult, type ApiResult} from "./client";

// Public business data: search, business page, free times, registration and BESTI approval

export async function getBusinesses(
    category?: string,
    city?: string,
    q?: string,
    date?: string,
    from?: string,
    to?: string,
    lat?: string,
    lng?: string,
    km?: string,
    page?: string,
    sort?: string,
    minRating?: string,
    persons?: string // "2"-"8" = BESTI sammen
): Promise<BusinessPage> {
    const params = new URLSearchParams();
    if (category) params.set("category", category);
    if (city) params.set("city", city);
    if (q) params.set("q", q);
    if (date) params.set("date", date);
    if (from) params.set("from", from);
    if (to) params.set("to", to);
    if (lat) params.set("lat", lat);
    if (lng) params.set("lng", lng);
    if (km) params.set("maxKm", km);
    if (page) params.set("page", page);
    if (sort) params.set("sort", sort);
    if (minRating) params.set("minRating", minRating);
    if (persons) params.set("persons", persons);

    // forwardIp: the API limits searches per visitor, not for the whole site at once
    const res = await apiFetch(`/api/businesses?${params}`, { forwardIp: true });

    if (!res.ok) {
        throw new Error(`Kunne ikke hente bedrifter (${res.status})`);
    }

    return res.json();
}

export const getBusiness = cache(async (id: string): Promise<BusinessDetails | null> => {
    const res = await apiFetch(`/api/businesses/${id}`);
    if (res.status === 404) {
        return null;
    }

    if (!res.ok) {
        throw new Error(`Kunne ikke hente bedriften (${res.status})`);
    }

    return res.json();
});

// The public page by its short address (bestiapp.no/klipp-og-stil-frisor-gjovik)
// An old page address: the address the firm has now, or null
export async function getRedirectSlug(slug: string): Promise<string | null> {
    if (!/^[a-z0-9-]{1,80}$/.test(slug)) {
        return null;
    }
    const res = await apiFetch(`/api/businesses/slug-redirect/${slug}`);
    if (!res.ok) {
        return null;
    }
    const data = (await res.json()) as { slug?: string };
    return data.slug ?? null;
}

export const getBusinessBySlug = cache(async (slug: string): Promise<BusinessDetails | null> => {
    // Only a-z, 0-9 and dashes can be a business; /favicon.png or /wp-admin never reach the API
    if (!/^[a-z0-9-]{1,80}$/.test(slug)) {
        return null;
    }
    const res = await apiFetch(`/api/businesses/by-slug/${slug}`);
    if (res.status === 404) {
        return null;
    }

    if (!res.ok) {
        throw new Error(`Kunne ikke hente bedriften (${res.status})`);
    }

    return res.json();
});

export async function getCities(): Promise<string[]> {
    const res = await apiFetch("/api/cities");

    if (!res.ok) {
        throw new Error(`Kunne ikke hente byer (${res.status})`);
    }

    return res.json();
}

// "Velg dag": free times day by day from a date (7 days, up to 42 for the month calendar);
// without employeeId = anyone free (Hvem som helst)
// persons 2-8: BESTI sammen, only times when that many employees are free together
// Kurs: the coming course dates with places left (null = not a kurs)
export async function getCourseDates(serviceId: string): Promise<CourseDate[] | null> {
    const res = await apiFetch(`/api/services/${serviceId}/course-dates`, { forwardIp: true });
    if (res.status === 404) {
        return null;
    }
    if (!res.ok) {
        throw new Error(`Kunne ikke hente kursdatoer (${res.status})`);
    }
    return res.json();
}

// extra = "Legg til en tjeneste til": the extra services make every visit longer
export async function getFreeDays(serviceId: string, employeeId: string | undefined, from: string, units = 1, persons = 1, days = 7, extra: string[] = []): Promise<FreeDay[] | null> {
    const params = new URLSearchParams({serviceId, from, units: String(units), persons: String(persons), days: String(days)});
    if (extra.length > 0) {
        params.set("extra", extra.join(","));
    }
    if (employeeId) {
        params.set("employeeId", employeeId);
    }
    // forwardIp: the API limits free-time lookups per visitor, not for the whole site at once
    const res = await apiFetch(`/api/availability/days?${params}`, { forwardIp: true });
    if (res.status === 404) {
        return null;
    }
    if (!res.ok) {
        throw new Error(`Kunne ikke hente ledige tider (${res.status})`);
    }
    return res.json();
}

export async function registerBusiness(input: Record<string, string | boolean>): Promise<ApiResult> {
    return toResult(await apiFetch("/api/businesses/register", { method: "POST", body: input, forwardIp: true }));
}

// "Få et forslag gratis": the business asks BESTI to make its page and send a link (no account needed)
export async function sendProposalRequest(input: Record<string, string>): Promise<ApiResult> {
    return toResult(await apiFetch("/api/forslag", { method: "POST", body: input, forwardIp: true }));
}

// "Forslag til {Firma}": a hidden page BESTI set up, opened with its secret preview link (null = wrong or expired link)
export async function getBusinessPreview(slug: string, code: string): Promise<BusinessDetails | null> {
    if (!/^[a-z0-9-]{1,80}$/.test(slug) || !/^[A-Za-z0-9_-]{20,64}$/.test(code)) {
        return null;
    }
    const res = await apiFetch(`/api/businesses/by-slug/${slug}/preview/${encodeURIComponent(code)}`);
    return res.ok ? res.json() : null;
}

// After "Fortsett med Google": the business goes on the logged-in account (no e-mail or password in the form)
export async function registerBusinessForMe(token: string, input: Record<string, string | boolean>): Promise<ApiResult> {
    return toResult(await apiFetch("/api/me/business", { method: "POST", token, body: input, forwardIp: true }));
}

// "Hent fra Brønnøysund": name and address of an active business in Enhetsregisteret
export type RegistryBusiness = { name: string | null; address: string | null; postalCode: string | null; city: string | null };

export async function lookupBusinessRegistry(orgNumber: string): Promise<{ ok: true; business: RegistryBusiness } | { ok: false; message: string }> {
    const res = await apiFetch(`/api/brreg/${encodeURIComponent(orgNumber)}`, { forwardIp: true });
    const body = await res.json().catch(() => null);
    return res.ok
        ? { ok: true, business: body }
        : { ok: false, message: body?.message ?? body?.detail ?? "Brønnøysundregistrene svarer ikke akkurat nå. Fyll ut feltene selv." };
}

// BESTI's approval link for a new business; null when the link is wrong or already used
export async function getBusinessApproval(token: string): Promise<BusinessApproval | null> {
    const res = await apiFetch(`/api/godkjenn?${new URLSearchParams({ token })}`, { forwardIp: true });
    if (res.status === 404) {
        return null;
    }
    if (!res.ok) {
        throw new Error(`Kunne ikke hente bedriften (${res.status})`);
    }
    return res.json();
}

export async function approveBusiness(token: string): Promise<ApiResult> {
    return toResult(await apiFetch("/api/godkjenn", { method: "POST", body: { token }, forwardIp: true }));
}

export async function rejectBusiness(token: string): Promise<ApiResult> {
    return toResult(await apiFetch("/api/godkjenn/avvis", { method: "POST", body: { token }, forwardIp: true }));
}

// "Anbefalt av …" on /for-bedrifter?verv=CODE: the name of the colleague, or null for an unknown code
// "Tips en venn": the first name of the customer behind a share link; null = not a usable tip
export async function getTipsInvite(code: string, businessId: string): Promise<string | null> {
    if (!/^[A-Za-z0-9]{5,12}$/.test(code)) {
        return null;
    }
    const res = await apiFetch(`/api/tips/${encodeURIComponent(code)}?business=${encodeURIComponent(businessId)}`,
        { forwardIp: true }).catch(() => null);
    if (!res?.ok) {
        return null;
    }
    return (await res.json()).firstName ?? null;
}

export async function getReferrer(code: string): Promise<string | null> {
    if (!/^[A-Za-z0-9]{4,12}$/.test(code)) {
        return null;
    }
    const res = await apiFetch(`/api/anbefal/${encodeURIComponent(code)}`, { forwardIp: true }).catch(() => null);
    if (!res?.ok) {
        return null;
    }
    return (await res.json()).businessName ?? null;
}
