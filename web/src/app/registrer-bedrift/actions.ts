"use server";

import { redirect } from "next/navigation";
import { registerBusiness, registerBusinessForMe } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

const FIELDS = ["businessName", "orgNumber", "category", "email", "contactEmail", "phone", "address", "postalCode", "city", "password", "referralSource", "referralCode"];

function read(formData: FormData) {
    const input: Record<string, string> = {};
    for (const field of FIELDS) {
        input[field] = String(formData.get(field) ?? "").trim();
    }
    input.password = String(formData.get("password") ?? ""); // never trimmed
    return { input, acceptDataProcessing: formData.get("acceptDataProcessing") === "on" };
}

function failed(message: string, input: Record<string, string>, acceptDataProcessing: boolean): FormState {
    delete input.password; // never sent back to the browser
    return { error: message, values: { ...input, acceptDataProcessing: acceptDataProcessing ? "on" : "" } };
}

// With e-mail and password: the owner confirms the e-mail, then BESTI approves
export async function registerAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const { input, acceptDataProcessing } = read(formData);
    const result = await registerBusiness({ ...input, acceptDataProcessing });
    if (!result.ok) {
        return failed(result.message, input, acceptDataProcessing);
    }
    redirect("/logg-inn?registrert=1");
}

// After "Fortsett med Google": the business goes on the logged-in account and straight to BESTI's approval
export async function registerForMeAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/registrer-bedrift/fullfor");
    }
    const { input, acceptDataProcessing } = read(formData);
    const result = await registerBusinessForMe(token, { ...input, email: "", password: "", acceptDataProcessing });
    if (!result.ok) {
        return failed(result.message, input, acceptDataProcessing);
    }
    redirect("/registrer-bedrift/ferdig");
}
