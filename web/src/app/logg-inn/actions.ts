"use server";

import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { getMe, login } from "@/lib/api";
import { setToken, TOKEN_COOKIE } from "@/lib/auth";
import { safeRedirectPath } from "@/lib/safeRedirect";
import { FormState } from "@/lib/formState";

export async function loginAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const email = String(formData.get("email") ?? "");
    const password = String(formData.get("password") ?? "");

    const result = await login(email, password);
    if (result === "tooMany") {
        return { error: "For mange forsøk. Prøv igjen om litt.", values: { email } };
    }
    if (result === "lockedOut") {
        return { error: "For mange feil passord. Vent 5 minutter og prøv igjen, eller velg «Glemt passord».", values: { email } };
    }
    if (result === "noContact") {
        return { error: "Vi fikk ikke kontakt med BESTI akkurat nå. Prøv igjen om litt.", values: { email } };
    }
    if (!result) {
        return {
            error: "Feil e-post eller passord. Har du nettopp opprettet konto? Bekreft e-posten først.",
            values: { email },
        };
    }

    await setToken(result.accessToken, result.expiresIn);
    // Customers go back to where they were (e.g. the chosen time), businesses to their panel,
    // employees to their work plan (unless they were on their way somewhere)
    const me = await getMe(result.accessToken);
    const safeNext = safeRedirectPath(String(formData.get("neste") ?? ""));
    // A business may come from a link into the panel (e.g. "Les og svar her" in a message e-mail)
    const businessNext = safeNext.startsWith("/panel") ? safeNext : "/panel";
    redirect(me?.isBusiness ? businessNext : me?.isStaff && safeNext === "/" ? "/ansatt" : safeNext);
}

export async function logoutAction() {
    const cookieStore = await cookies();
    cookieStore.delete(TOKEN_COOKIE);
    redirect("/logg-inn");
}
