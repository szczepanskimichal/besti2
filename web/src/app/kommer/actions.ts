"use server";
import { redirect } from "next/navigation";
import { confirmAttendance } from "@/lib/api";

// "Ja, jeg kommer" from the link in the reminder e-mail
export async function confirmAttendanceAction(formData: FormData) {
    const result = await confirmAttendance(String(formData.get("token") ?? ""));
    redirect(result.ok ? "/kommer?svar=ja" : "/kommer?svar=feil");
}
