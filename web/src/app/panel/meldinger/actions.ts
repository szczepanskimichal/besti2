"use server";
import { redirect } from "next/navigation";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";
import { sendChatMessage } from "@/components/BookingChat/chatAction";

export async function sendPanelMessageAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/panel");
    }
    return sendChatMessage(token, "panel", formData, (id) => `/panel/meldinger/${id}`);
}
