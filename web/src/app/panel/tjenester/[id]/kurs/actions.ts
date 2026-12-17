"use server";
import { redirect } from "next/navigation";
import { revalidatePath } from "next/cache";
import { createCourseDate, deleteCourseDate } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";

const FIELDS = ["employeeId", "date", "fromTime", "toTime", "days"];

// "Legg til kursdato": errors come back to the form with what was typed
export async function addCourseDateAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const serviceId = String(formData.get("serviceId") ?? "");
    const values = Object.fromEntries(FIELDS.map((f) => [f, String(formData.get(f) ?? "")]));
    const result = await createCourseDate(token, serviceId, {
        employeeId: values.employeeId,
        date: values.date,
        fromTime: values.fromTime,
        toTime: values.toTime,
        days: Number(values.days) || 1,
    });
    if (!result.ok) {
        return { error: result.message, values };
    }
    redirect(`/panel/tjenester/${encodeURIComponent(serviceId)}/kurs?lagt-til=1`);
}

// Only a date nobody has a place on; otherwise the page shows why
export async function deleteCourseDateAction(formData: FormData) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const serviceId = String(formData.get("serviceId") ?? "");
    const result = await deleteCourseDate(token, String(formData.get("courseDateId") ?? ""));
    revalidatePath(`/panel/tjenester/${serviceId}/kurs`);
    redirect(`/panel/tjenester/${encodeURIComponent(serviceId)}/kurs?${result.ok ? "slettet=1" : "feil=slett"}`);
}
