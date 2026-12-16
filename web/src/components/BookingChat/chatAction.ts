import { revalidatePath } from "next/cache";
import { sendBookingMessage } from "@/lib/api";
import type { FormState } from "@/lib/formState";

// The shared part of both send actions: a ready line (quick) or the typed text, plus an optional photo
export async function sendChatMessage(token: string, side: "me" | "panel", formData: FormData,
                                      page: (bookingId: string) => string): Promise<FormState> {
    const bookingId = String(formData.get("bookingId") ?? "");
    const quick = formData.get("quick");
    const text = String(quick ?? formData.get("text") ?? "");
    const file = formData.get("photo");
    const photo = !quick && file instanceof File && file.size > 0 ? file : null;
    const result = await sendBookingMessage(token, side, bookingId, text, photo);
    if (!result.ok) {
        return { error: result.message, values: { text: quick ? "" : text } };
    }
    revalidatePath(page(bookingId));
    return {};
}
