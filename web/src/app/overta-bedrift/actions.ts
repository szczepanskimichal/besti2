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

    const result = await takeOverBusiness(code, password, accept);
    if (!result.ok) {
        return { error: result.message, values: { acceptDataProcessing: accept ? "on" : "" } };
    }

    // The account is ready and confirmed: straight into the panel (or to the login page if that fails)
    const session = await login(email, password);
    if (!session || typeof session === "string") {
        redirect("/logg-inn");
    }
    await setToken(session.accessToken, session.expiresIn);
    redirect("/panel");
}
