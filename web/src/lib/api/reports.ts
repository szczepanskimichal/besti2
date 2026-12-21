import { apiFetch, toResult, type ApiResult } from "./client";
import type { ReportKind } from "../types";

// "Rapporter": a customer ("me") or a business owner ("panel") tells BESTI about a review or a message
export async function reportContent(token: string, side: "me" | "panel", kind: ReportKind, targetId: string,
                                    reason: string, details: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/${side}/rapporter`,
        { method: "POST", token, body: { kind, targetId, reason, details } }),
        "Kunne ikke sende rapporten. Prøv igjen.");
}

// "Blokker" the person who wrote this BESTI-chat line, and take it back
export async function blockChatAuthor(token: string, messageId: string): Promise<ApiResult> {
    return toResult(await apiFetch("/api/me/blokker", { method: "POST", token, body: { messageId } }),
        "Kunne ikke blokkere. Prøv igjen.");
}

export async function unblockPerson(token: string, blockId: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/me/blokker/${encodeURIComponent(blockId)}`, { method: "DELETE", token }),
        "Kunne ikke oppheve blokkeringen. Prøv igjen.");
}
