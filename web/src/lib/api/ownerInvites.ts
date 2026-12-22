import type {OwnerInvite} from "@/lib/types";
import {apiFetch, toResult, type ApiResult} from "./client";

// /overta-bedrift: the owner takes over the page BESTI set up ("Vi setter opp alt for deg")

// The link in the e-mail (null = unknown, expired or already taken over)
export async function getOwnerInvite(code: string): Promise<OwnerInvite | null> {
    const res = await apiFetch(`/api/owner-invites/${encodeURIComponent(code)}`, { forwardIp: true });
    return res.ok ? res.json() : null;
}

export async function takeOverBusiness(code: string, password: string, acceptDataProcessing: boolean,
                                        phone?: string): Promise<ApiResult> {
    return toResult(await apiFetch(`/api/owner-invites/${encodeURIComponent(code)}/take-over`,
        { method: "POST", body: { password, acceptDataProcessing, phone: phone || null }, forwardIp: true }));
}
