"use server";

import { redirect } from "next/navigation";
import { createBooking, createInvite, joinWaitlist, registerAndBook, setRebookReminder } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

// "Legg til en tjeneste til": the ids of the extra services from the hidden field (the API checks them)
function readExtras(formData: FormData): string[] {
    return String(formData.get("extraServiceIds") ?? "").split(",").filter((id) => /^[0-9a-f-]{36}$/i.test(id)).slice(0, 3);
}

export async function createBookingAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const businessSlug = String(formData.get("businessSlug"));
    // Only a real page address, so the redirects below can never lead to another website
    if (!/^[a-z0-9-]{1,80}$/.test(businessSlug)) {
        return { error: "Noe gikk galt. Last inn siden på nytt." };
    }
    const serviceId = String(formData.get("serviceId"));
    const employeeId = String(formData.get("employeeId"));
    const startUtc = String(formData.get("startUtc"));
    const date = String(formData.get("date"));
    const units = Number(formData.get("units") ?? 1);
    const extras = readExtras(formData);
    const token = await getToken();
    if (!token) {
        // Come back to the same time after logging in
        const source = String(formData.get("source") ?? "");
        const tips = String(formData.get("tipsCode") ?? "");
        const course = String(formData.get("courseDateId") ?? "");
        const back = course
            ? `/${businessSlug}/bestill?${new URLSearchParams({ tjeneste: serviceId, kurs: course, ...(source ? { kilde: source } : {}) })}`
            : `/${businessSlug}/bestill?${new URLSearchParams({ tjeneste: serviceId, ansatt: employeeId, dato: date, tid: startUtc, antall: String(units), ...(source ? { kilde: source } : {}), ...(tips ? { tips } : {}), ...(extras.length > 0 ? { ekstra: extras.join(",") } : {}) })}`;
        redirect(`/logg-inn?neste=${encodeURIComponent(back)}`);
    }
    // Name and email come from the account in the API
    const result = await createBooking({
        serviceId,
        employeeId,
        startUtc,
        customerName: "",
        customerPhone: String(formData.get("customerPhone") ?? ""),
        customerEmail: "",
        // "Ja, send meg tilbud": the box is never ticked in advance (markedsføringsloven § 15)
        marketingConsent: formData.get("offers") === "on",
        note: String(formData.get("note") ?? ""),
        units,
        source: String(formData.get("source") ?? "") || undefined,
        tipsCode: String(formData.get("tipsCode") ?? "") || undefined,
        visitAddress: String(formData.get("visitAddress") ?? "") || undefined,
        courseDateId: String(formData.get("courseDateId") ?? "") || undefined,
        extraServiceIds: extras.length > 0 ? extras : undefined,
    }, token);
    const basePath = `/${businessSlug}/bestill`;

    if (!result.ok) {
        return {
            error: result.message,
            values: {
                customerPhone: String(formData.get("customerPhone") ?? ""),
                note: String(formData.get("note") ?? ""),
                visitAddress: String(formData.get("visitAddress") ?? ""),
                offers: formData.get("offers") === "on" ? "on" : "",
            },
        };
    }

    const params = new URLSearchParams({ tjeneste: serviceId, ansatt: employeeId, tid: startUtc });
    if (extras.length > 0) {
        params.set("ekstra", extras.join(","));
    }
    redirect(`${basePath}/bekreftet?${params}`);
}

// BESTI sammen: the invitation is made, then the inviter shares the link from /invitasjon/{token}
export async function createInviteAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const businessSlug = String(formData.get("businessSlug"));
    if (!/^[a-z0-9-]{1,80}$/.test(businessSlug)) {
        return { error: "Noe gikk galt. Last inn siden på nytt." };
    }
    const serviceId = String(formData.get("serviceId"));
    const employeeId = String(formData.get("employeeId") ?? "");
    const startUtc = String(formData.get("startUtc"));
    const date = String(formData.get("date"));
    const units = Number(formData.get("units") ?? 1);
    const persons = Number(formData.get("persons") ?? 2);
    const organizerJoins = formData.get("organizerJoins") !== "0";
    const values = {
        phone: String(formData.get("phone") ?? ""),
        note: String(formData.get("note") ?? ""),
        payMode: String(formData.get("payMode") ?? "HverSelv"),
        decisionMinutes: String(formData.get("decisionMinutes") ?? "30"),
    };
    const token = await getToken();
    if (!token) {
        const back = `/${businessSlug}/bestill?${new URLSearchParams({ tjeneste: serviceId, ansatt: employeeId, dato: date, tid: startUtc, antall: String(units), sammen: String(persons), ...(organizerJoins ? {} : { selv: "0" }) })}`;
        redirect(`/logg-inn?neste=${encodeURIComponent(back)}`);
    }
    const result = await createInvite({
        serviceId,
        employeeId: employeeId || null,
        startUtc,
        phone: values.phone,
        payMode: values.payMode === "JegSpanderer" ? "JegSpanderer" : "HverSelv",
        decisionMinutes: Number(values.decisionMinutes),
        note: values.note,
        units,
        persons,
        organizerJoins,
    }, token);
    if (!result.ok) {
        return { error: result.message, values };
    }
    redirect(`/invitasjon/${result.token}?ny=1`);
}

// "Si fra hvis det blir ledig": saved = show "Du står på ventelisten"
export type WaitlistFormState = FormState & { saved?: boolean };

export async function joinWaitlistAction(_previous: WaitlistFormState, formData: FormData): Promise<WaitlistFormState> {
    const serviceId = String(formData.get("serviceId") ?? "");
    const employeeId = String(formData.get("employeeId") ?? "");
    const date = String(formData.get("date") ?? "");
    const token = await getToken();
    if (!token) {
        return { error: "Logg inn for å stå på venteliste." };
    }
    const result = await joinWaitlist(token, { serviceId, employeeId: employeeId === "" ? null : employeeId, date });
    return result.ok ? { saved: true, values: { date } } : { error: result.message, values: { date } };
}

// "Tid for ny time?" on the confirmation page: saved = the chosen number of weeks (0 = Nei takk)
export type RebookFormState = FormState & { weeks?: number };

export async function setRebookReminderAction(_previous: RebookFormState, formData: FormData): Promise<RebookFormState> {
    const token = await getToken();
    if (!token) {
        return { error: "Logg inn igjen for å lagre påminnelsen." };
    }
    const weeks = Number(formData.get("weeks") ?? 0);
    const employeeId = String(formData.get("employeeId") ?? "");
    const result = await setRebookReminder(token, {
        serviceId: String(formData.get("serviceId") ?? ""),
        employeeId: employeeId === "" ? null : employeeId,
        weeks,
    });
    return result.ok ? { weeks } : { error: result.message };
}

// Not logged in: account and booking in one step. The time is booked when the customer clicks the e-mail link
export async function registerAndBookAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const businessSlug = String(formData.get("businessSlug"));
    if (!/^[a-z0-9-]{1,80}$/.test(businessSlug)) {
        return { error: "Noe gikk galt. Last inn siden på nytt." };
    }
    const text = (field: string) => String(formData.get(field) ?? "").trim();
    const values = {
        fullName: text("fullName"),
        email: text("email"),
        phone: text("phone"),
        note: text("note"),
        visitAddress: text("visitAddress"),
        offers: formData.get("offers") === "on" ? "on" : "",
    };
    const result = await registerAndBook({
        fullName: values.fullName,
        email: values.email,
        password: String(formData.get("password") ?? ""), // never trimmed, never sent back
        phone: values.phone,
        businessSlug,
        serviceId: text("serviceId"),
        employeeId: text("employeeId"),
        startUtc: text("startUtc"),
        units: Number(formData.get("units") ?? 1),
        note: values.note || undefined,
        source: text("source") || undefined,
        tipsCode: text("tipsCode") || undefined,
        visitAddress: values.visitAddress || undefined,
        // "Ja, send meg tilbud": never ticked in advance (markedsføringsloven § 15)
        marketingConsent: values.offers === "on",
        extraServiceIds: readExtras(formData),
    });
    if (!result.ok) {
        return { error: result.message, values };
    }
    redirect(`/${businessSlug}/bestill/sjekk-epost`);
}
