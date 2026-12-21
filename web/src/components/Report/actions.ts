"use server";
import { reportContent } from "@/lib/api";
import type { ApiResult } from "@/lib/api/client";
import { getToken } from "@/lib/auth";
import type { ReportKind } from "@/lib/types";

const KINDS: ReportKind[] = ["vurdering", "melding", "sammen"];

// "Rapporter": sends the report to BESTI (saved for /admin and e-mailed to post@)
export async function reportAction(side: "me" | "panel", kind: ReportKind, targetId: string, reason: string,
                                   details: string): Promise<ApiResult> {
    const token = await getToken();
    if (!token) {
        return { ok: false, message: "Logg inn for å rapportere." };
    }
    if (!KINDS.includes(kind) || !/^[0-9a-f-]{36}$/i.test(targetId)) {
        return { ok: false, message: "Kunne ikke sende rapporten. Prøv igjen." };
    }
    return reportContent(token, side === "panel" ? "panel" : "me", kind, targetId, reason, details.slice(0, 500));
}
