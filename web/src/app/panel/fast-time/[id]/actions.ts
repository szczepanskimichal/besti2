"use server";

import { redirect } from "next/navigation";
import { makeBookingSeries, stopBookingSeries } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

const DAY = /^\d{4}-\d{2}-\d{2}$/;

// "Gjør til fast time": back to the same page with how many were made and which times were taken
export async function makeSeriesAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/panel");
    }
    const bookingId = String(formData.get("bookingId") ?? "");
    const day = String(formData.get("dag") ?? "");
    const weeks = Number(formData.get("weeks") ?? 0);
    if (!/^[0-9a-f-]{36}$/i.test(bookingId) || !DAY.test(day)) {
        return { error: "Noe gikk galt. Last inn siden på nytt." };
    }
    const result = await makeBookingSeries(token, bookingId, weeks);
    if (!result.ok) {
        return { error: result.message, values: { weeks: String(weeks) } };
    }
    const query = new URLSearchParams({ dag: day, laget: String(result.created.length) });
    if (result.conflicts.length > 0) {
        query.set("kolliderer", result.conflicts.join(","));
    }
    redirect(`/panel/fast-time/${bookingId}?${query}`);
}

// "Avslutt fast time": the coming visits after this one are cancelled
export async function stopSeriesAction(formData: FormData) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/panel");
    }
    const bookingId = String(formData.get("bookingId") ?? "");
    const day = String(formData.get("dag") ?? "");
    if (!/^[0-9a-f-]{36}$/i.test(bookingId) || !DAY.test(day)) {
        redirect("/panel");
    }
    const cancelled = await stopBookingSeries(token, bookingId);
    redirect(`/panel/fast-time/${bookingId}?${new URLSearchParams({ dag: day, avsluttet: String(cancelled ?? "feil") })}`);
}
