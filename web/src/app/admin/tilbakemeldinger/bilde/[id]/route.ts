import { API_URL } from "@/lib/api/client";
import { getToken } from "@/lib/auth";

// A screenshot from "Gi oss tilbakemelding": only through the admin's own login, never a public address
export async function GET(_request: Request, { params }: { params: Promise<{ id: string }> }) {
    const { id } = await params;
    const token = await getToken();
    if (!token || !/^[0-9a-f-]{36}$/i.test(id)) {
        return new Response(null, { status: 404 });
    }
    const res = await fetch(`${API_URL}/api/admin/tilbakemeldinger/${id}/bilde`, {
        headers: { Authorization: `Bearer ${token}` },
        cache: "no-store",
    });
    if (!res.ok) {
        return new Response(null, { status: 404 });
    }
    return new Response(await res.arrayBuffer(), {
        headers: { "Content-Type": "image/webp", "Cache-Control": "private, no-store" },
    });
}
