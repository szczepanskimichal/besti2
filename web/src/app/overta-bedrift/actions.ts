"use server";

import { redirect } from "next/navigation";
import { login, takeOverBusiness } from "@/lib/api";
import { setToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

// "Ta over siden": makes the owner account, logs in and opens the panel
export async function takeOverAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const code = String(formData.get("kode") ?? "");
    const email = String(formData.get("email") ?? "");
    const password = String(formData.get("password") ?? "");
    const accept = formData.get("acceptDataProcessing") === "on";
    const phone = String(formData.get("phone") ?? "").trim();
    // "Jeg driver næringsvirksomhet": the page is taken over as a business, not as a consumer
    const businessUse = formData.get("businessUse") === "on";
    if (!businessUse) {
        return { error: "Kryss av for at du driver næringsvirksomhet. BESTI er en tjeneste for bedrifter.",
            values: { acceptDataProcessing: accept ? "on" : "", phone } };
    }

    const result = await takeOverBusiness(code, password, accept, phone);
    if (!result.ok) {
        return { error: result.message, values: { acceptDataProcessing: accept ? "on" : "", businessUse: "on", phone } };
    }

    // The account is ready and confirmed: straight into the panel (or to the login page if that fails)
    const session = await login(email, password);
    if (!session || typeof session === "string") {
        redirect("/logg-inn");
    }
    await setToken(session.accessToken, session.expiresIn);
    redirect("/panel");
}
