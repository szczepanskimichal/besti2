"use server";

import { redirect } from "next/navigation";
import { sendProposalRequest } from "@/lib/api";
import type { FormState } from "@/lib/formState";

const FIELDS = ["businessName", "link", "orgNumber", "contact", "source", "website"] as const;
const PLACES = ["topp", "midt", "bunn", "sticky", "forside"];

// "Send meg et forslag": errors back to the form with what was typed, success goes to the thank-you page
export async function sendProposalAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const input: Record<string, string> = {};
    for (const field of FIELDS) {
        input[field] = String(formData.get(field) ?? "").slice(0, 400);
    }
    const result = await sendProposalRequest(input);
    if (!result.ok) {
        return { error: result.message, values: input };
    }
    const place = String(formData.get("plass") ?? "");
    const query = new URLSearchParams({ fra: input.source, ...(PLACES.includes(place) ? { plass: place } : {}) });
    redirect(`/forslag/takk?${query}`);
}
