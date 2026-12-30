"use server";

import { redirect } from "next/navigation";
import { revalidatePath } from "next/cache";
import { createAdminBusiness, decideBusiness, setAdminPageTheme, setAdminSlug, deleteAdminBusinessImage, deleteUnclaimedBusiness, setAdminBusinessDescription, uploadAdminBusinessImage, hideReview, inviteBusinessOwner, makeBusinessPreviewLink, removeReportedContent, reopenBusiness, resendConfirmation, setAdminNote, setFeedbackHandled, setProposalHandled, setReportHandled, showReview, suspendBusiness } from "@/lib/api";
import type { FormState } from "@/lib/formState";
import { getToken } from "@/lib/auth";

async function adminToken() {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/admin");
    }
    return token;
}

// "Godkjenn" or (after the confirm step) "Avvis" a business that waits for approval
export async function decideAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const approve = formData.get("decision") === "godkjenn";
    const result = await decideBusiness(token, id, approve);
    if (!result.ok) {
        redirect(`/admin?feil=${encodeURIComponent(result.message)}`);
    }
    // A rejected business is deleted: back to the overview
    redirect(approve ? `/admin/bedrifter/${encodeURIComponent(id)}?godkjent=1` : "/admin?avvist=1");
}

export async function noteAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await setAdminNote(token, id, String(formData.get("note") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}?${result.ok ? "lagret=1" : `feil=${encodeURIComponent(result.message)}`}`);
}

// "Steng bedriften" (with a reason) or "Åpne igjen"
export async function suspendAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = formData.get("open") === "1"
        ? await reopenBusiness(token, id)
        : await suspendBusiness(token, id, String(formData.get("reason") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}?${result.ok ? "endret=1" : `feil=${encodeURIComponent(result.message)}`}`);
}

// "Skjul" (with a reason) or "Vis igjen" a review; back to the list it came from
export async function reviewAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const back = formData.get("back") === "skjulte" ? "/admin/vurderinger?vis=skjulte" : "/admin/vurderinger";
    const result = formData.get("show") === "1"
        ? await showReview(token, id)
        : await hideReview(token, id, String(formData.get("reason") ?? ""));
    const separator = back.includes("?") ? "&" : "?";
    redirect(`${back}${separator}${result.ok ? "endret=1" : `feil=${encodeURIComponent(result.message)}`}#v-${id}`);
}

// "Gi oss tilbakemelding": mark one as handled (or open again)
export async function feedbackHandledAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    await setFeedbackHandled(token, id, formData.get("angre") !== "1");
    redirect(`/admin/tilbakemeldinger#t-${id}`);
}

// "Få et forslag gratis": mark one as handled (the page is made and the link sent), or open it again
export async function proposalHandledAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    await setProposalHandled(token, id, formData.get("angre") !== "1");
    redirect(`/admin/forslag#f-${id}`);
}

// "Rapporter": mark one as handled (or open again), or hide the review / delete the message
export async function reportHandledAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    await setReportHandled(token, id, formData.get("angre") !== "1");
    revalidatePath("/admin/rapporter");
    redirect(`/admin/rapporter#r-${id}`);
}

export async function removeReportedAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    await removeReportedContent(token, id);
    revalidatePath("/admin/rapporter");
    redirect(`/admin/rapporter#r-${id}`);
}

// "Send ny bekreftelseslenke" to a customer who never got the first e-mail
export async function resendAction(formData: FormData) {
    const token = await adminToken();
    const q = String(formData.get("q") ?? "");
    const result = await resendConfirmation(token, String(formData.get("id") ?? ""));
    redirect(`/admin/kunder?q=${encodeURIComponent(q)}&${result.ok ? "sendt=1" : `feil=${encodeURIComponent(result.message)}`}`);
}

const SETUP_FIELDS = ["businessName", "orgNumber", "category", "phone", "address", "postalCode", "city", "contactEmail", "priceList", "referralSource", "referralCode"];

// "Sett opp bedriften": on an error every field stays filled in
export async function setupBusinessAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await adminToken();
    const input: Record<string, string> = {};
    for (const field of SETUP_FIELDS) {
        input[field] = String(formData.get(field) ?? "");
    }
    const result = await createAdminBusiness(token, input);
    if (!result.ok) {
        return { error: result.message, values: input };
    }
    redirect(`/admin/bedrifter/${encodeURIComponent(result.id)}?satt-opp=1`);
}

// "Send lenken": the owner gets the e-mail to take the page over
export async function inviteOwnerAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await inviteBusinessOwner(token, id, String(formData.get("email") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}?${result.ok ? "sendt=1" : `feil=${encodeURIComponent(result.message)}`}`);
}

// "Lag forhåndsvisning": for a page set up before preview links existed
export async function previewLinkAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await makeBusinessPreviewLink(token, id);
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}${result.ok ? "" : `?feil=${encodeURIComponent(result.message)}`}`);
}

// "Slett siden" (after the confirm step) for a page nobody has taken over
export async function deleteUnclaimedAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await deleteUnclaimedBusiness(token, id);
    redirect(result.ok ? "/admin/bedrifter?slettet=1" : `/admin/bedrifter/${encodeURIComponent(id)}?feil=${encodeURIComponent(result.message)}`);
}

// "Bilder og beskrivelse" on a page nobody owns yet: logo or a photo (errors back to the form, success reloads)
export async function adminUploadImageAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const kind = formData.get("kind") === "logo" ? "logo" : "gallery";
    const file = formData.get("image");
    if (!(file instanceof File) || file.size === 0) {
        return { error: "Velg et bilde." };
    }
    const result = await uploadAdminBusinessImage(token, id, kind, file);
    if (!result.ok) {
        return { error: result.message };
    }
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}?bilde=${kind}#bilder`);
}

export async function adminDeleteImageAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await deleteAdminBusinessImage(token, id, String(formData.get("imageId") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}${result.ok ? "?bilde=slettet" : `?feil=${encodeURIComponent(result.message)}`}#bilder`);
}

export async function adminDescriptionAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await setAdminBusinessDescription(token, id, String(formData.get("description") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}${result.ok ? "?bilde=tekst" : `?feil=${encodeURIComponent(result.message)}`}#bilder`);
}

// "Adresse til siden": a shorter address when a firm asks; the old one redirects
export async function adminSlugAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await setAdminSlug(token, id, String(formData.get("slug") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}?${result.ok ? "adresse=1" : `feil=${encodeURIComponent(result.message)}`}`);
}

// "Velg bakgrunn for siden" when a firm asks us to do it
export async function adminPageThemeAction(formData: FormData) {
    const token = await adminToken();
    const id = String(formData.get("id") ?? "");
    const result = await setAdminPageTheme(token, id, String(formData.get("theme") ?? ""));
    redirect(`/admin/bedrifter/${encodeURIComponent(id)}?${result.ok ? "bakgrunn=1" : `feil=${encodeURIComponent(result.message)}`}`);
}
