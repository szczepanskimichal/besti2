"use server";
import { redirect } from "next/navigation";
import { getToken } from "@/lib/auth";
import type { FormState } from "@/lib/formState";
import { sendChatMessage } from "@/components/BookingChat/chatAction";

export async function sendMyMessageAction(_previous: FormState, formData: FormData): Promise<FormState> {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/min-besti");
    }
    return sendChatMessage(token, "me", formData, (id) => `/min-besti/meldinger/${id}`);
}
