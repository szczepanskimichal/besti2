"use server";

import { redirect } from "next/navigation";
import { sendFeedback } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

// "Gi oss tilbakemelding": on an error the text comes back to the form; on success a thank-you
export async function sendFeedbackAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/panel/tilbakemelding");
    }
    const text = String(formData.get("text") ?? "");
    const page = String(formData.get("page") ?? "");
    const file = formData.get("file");
    const result = await sendFeedback(token, text, page.startsWith("/panel") ? page : "",
        file instanceof File ? file : null);
    if (!result.ok) {
        return { error: result.message, values: { text } };
    }
    redirect("/panel/tilbakemelding?takk=1");
}
