import type {AdminAction, AdminBusinessDetails, AdminBusinessMedia, AdminProposal, AdminBusinessRow, AdminCustomer, AdminHealth, AdminOverview, AdminReasons, AdminReview} from "@/lib/types";
import {API_URL, UPLOAD_TIMEOUT_MS, apiFetch, safeFetch, toResult, type ApiResult} from "./client";
// /admin: only for the e-mails in Admin:Emails on the server. null = not an admin (or not logged in)

async function adminGet<T>(path: string, token: string): Promise<T | null> {
    const res = await apiFetch(path, { token });
    if (res.status === 401 || res.status === 403 || res.status === 404) {
        return null;
    }
    if (!res.ok) {
        throw new Error(`Kunne ikke hente ${path} (${res.status})`);
    }
    return res.json();
}

export function getAdminOverview(token: string): Promise<AdminOverview | null> {
    return adminGet("/api/admin/overview", token);
}

export function getAdminBusinesses(token: string, status?: string, q?: string): Promise<AdminBusinessRow[] | null> {
    const params = new URLSearchParams({ ...(status ? { status } : {}), ...(q ? { q } : {}) });
    return adminGet(`/api/admin/businesses?${params}`, token);
}

export function getAdminBusiness(token: string, id: string): Promise<AdminBusinessDetails | null> {
    return adminGet(`/api/admin/businesses/${encodeURIComponent(id)}`, token);
}

// "Gi oss tilbakemelding" from the businesses
export type AdminFeedback = {
    id: string;
    businessId: string;
    businessName: string;
    fromEmail: string;
    text: string;
    hasScreenshot: boolean;
    page: string | null;
    createdUtc: string;
    handledUtc: string | null;
};

export function getAdminFeedback(token: string): Promise<AdminFeedback[] | null> {
    return adminGet("/api/admin/tilbakemeldinger", token);
}

export async function setFeedbackHandled(token: string, id: string, handled: boolean): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/tilbakemeldinger/${encodeURIComponent(id)}/behandlet${handled ? "" : "?angre=true"}`,
        { method: "POST", token }));
}

// "Rapporter" from customers and businesses
export type AdminReport = {
    id: string;
    kind: string;
    reason: string;
    details: string | null;
    contentText: string;
    authorLabel: string;
    reporterEmail: string;
    businessName: string | null;
    link: string | null;
    createdUtc: string;
    handledUtc: string | null;
    contentRemovedUtc: string | null;
};

export function getAdminReports(token: string): Promise<AdminReport[] | null> {
    return adminGet("/api/admin/rapporter", token);
}

export async function setReportHandled(token: string, id: string, handled: boolean): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/rapporter/${encodeURIComponent(id)}/behandlet${handled ? "" : "?angre=true"}`,
        { method: "POST", token }));
}

export async function removeReportedContent(token: string, id: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/rapporter/${encodeURIComponent(id)}/fjern`, { method: "POST", token }));
}

export function getAdminReviews(token: string): Promise<AdminReview[] | null> {
    return adminGet("/api/admin/reviews", token);
}

export async function setAdminNote(token: string, id: string, note: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/note`,
        { method: "PUT", token, body: { note } }));
}

// "godkjenn" or "avvis" a business that waits for approval
export async function decideBusiness(token: string, id: string, approve: boolean): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/${approve ? "approve" : "reject"}`,
        { method: "POST", token }), "Bedriften venter ikke lenger på godkjenning.");
}

export function getAdminHiddenReviews(token: string): Promise<AdminReview[] | null> {
    return adminGet("/api/admin/reviews?skjult=true", token);
}

export function getAdminReasons(token: string): Promise<AdminReasons | null> {
    return adminGet("/api/admin/reasons", token);
}

export async function hideReview(token: string, id: string, reason: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/reviews/${encodeURIComponent(id)}/hide`,
        { method: "POST", token, body: { reason } }));
}

export async function showReview(token: string, id: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/reviews/${encodeURIComponent(id)}/show`, { method: "POST", token }));
}

export async function suspendBusiness(token: string, id: string, reason: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/suspend`,
        { method: "POST", token, body: { reason } }));
}

export async function reopenBusiness(token: string, id: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/reopen`, { method: "POST", token }));
}

export function findAdminCustomers(token: string, q: string): Promise<AdminCustomer[] | null> {
    return adminGet(`/api/admin/customers?q=${encodeURIComponent(q)}`, token);
}

export async function resendConfirmation(token: string, userId: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/customers/${encodeURIComponent(userId)}/resend-confirmation`,
        { method: "POST", token }));
}

export function getAdminHealth(token: string): Promise<AdminHealth | null> {
    return adminGet("/api/admin/health", token);
}

export function getAdminLog(token: string): Promise<AdminAction[] | null> {
    return adminGet("/api/admin/log", token);
}

// "Vi setter opp alt for deg": a hidden page from the salon's price list; the new id, or the error
export async function createAdminBusiness(token: string, input: Record<string, string>): Promise<{ ok: true; id: string } | { ok: false; message: string }> {
    const res = await apiFetch("/api/admin/businesses", { method: "POST", token, body: input });
    const body = await res.json().catch(() => null);
    return res.ok && body?.id
        ? { ok: true, id: body.id }
        : { ok: false, message: body?.message ?? "Kunne ikke sette opp bedriften. Prøv igjen." };
}

// "Forslag til {Firma}": the preview link's secret part for a hidden page nobody owns (made the first time)
export async function makeBusinessPreviewLink(token: string, id: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/preview-link`,
        { method: "POST", token }));
}

// Sends the take-over link to the owner (a new link replaces the old one)
export async function inviteBusinessOwner(token: string, id: string, email: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/owner-invite`,
        { method: "POST", token, body: { email } }));
}

// Only a page nobody has taken over yet
export async function deleteUnclaimedBusiness(token: string, id: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/delete-unclaimed`,
        { method: "POST", token }));
}

// Logo, photos and description for a page nobody owns yet (null = the page has an owner or is visible)
export function getAdminBusinessMedia(token: string, id: string): Promise<AdminBusinessMedia | null> {
    return adminGet<AdminBusinessMedia>(`/api/admin/businesses/${encodeURIComponent(id)}/media`, token);
}

// kind "logo" replaces the logo, "gallery" adds a photo (the first photo is the big picture at the top)
export async function uploadAdminBusinessImage(token: string, id: string, kind: "logo" | "gallery", file: File): Promise<ApiResult> {
    const body = new FormData();
    body.append("file", file);
    // Not apiFetch: FormData sets its own Content-Type (with the file boundary)
    const res = await safeFetch(`${API_URL}/api/admin/businesses/${encodeURIComponent(id)}/${kind}`, {
        method: "POST",
        headers: { Authorization: `Bearer ${token}` },
        body,
        cache: "no-store",
        signal: AbortSignal.timeout(UPLOAD_TIMEOUT_MS),
    });
    return toResult(res);
}

export async function deleteAdminBusinessImage(token: string, id: string, imageId: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/gallery/${encodeURIComponent(imageId)}`,
        { method: "DELETE", token }));
}

export async function setAdminBusinessDescription(token: string, id: string, description: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/description`,
        { method: "PUT", token, body: { description } }));
}

// "Få et forslag gratis": open ones first
export function getAdminProposals(token: string): Promise<AdminProposal[] | null> {
    return adminGet<AdminProposal[]>("/api/admin/forslag", token);
}

export async function setProposalHandled(token: string, id: string, handled: boolean): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/forslag/${encodeURIComponent(id)}/behandlet${handled ? "" : "?angre=true"}`,
        { method: "POST", token }));
}

// "Adresse til siden": a new page address; the old one keeps working as a redirect
export async function setAdminSlug(token: string, id: string, slug: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/slug`, { method: "PUT", token, body: { slug } }));
}

// "Velg bakgrunn for siden" for a firm that asked us (also a page the firm already owns)
export async function setAdminPageTheme(token: string, id: string, theme: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/admin/businesses/${encodeURIComponent(id)}/theme`, { method: "PUT", token, body: { theme } }));
}
