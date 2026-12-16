"use server";

import { redirect } from "next/navigation";
import { sendOffer } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

// "Send tilbud": the text stays in the form when something is wrong
export async function sendOfferAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const values = {
        title: String(formData.get("title") ?? ""),
        text: String(formData.get("text") ?? ""),
        validUntil: String(formData.get("validUntil") ?? ""),
    };
    const result = await sendOffer(token, {
        title: values.title,
        text: values.text,
        validUntil: /^\d{4}-\d{2}-\d{2}$/.test(values.validUntil) ? values.validUntil : null,
    });
    if (!result.ok) {
        return { error: result.message, values };
    }
    redirect(`/panel/tilbud?sendt=${result.sent}`);
}
