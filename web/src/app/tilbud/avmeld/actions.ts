"use server";

import { redirect } from "next/navigation";
import { unsubscribeOffers } from "@/lib/api";

// "Meld meg av": one press, no login
export async function unsubscribeAction(formData: FormData) {
    const code = String(formData.get("kode") ?? "");
    const ok = /^[A-Za-z0-9_-]{20,64}$/.test(code) && await unsubscribeOffers(code);
    redirect(ok ? "/tilbud/avmeld?ferdig=1" : `/tilbud/avmeld?kode=${encodeURIComponent(code)}`);
}
