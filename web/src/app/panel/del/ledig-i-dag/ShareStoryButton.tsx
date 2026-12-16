"use client";
import { useState } from "react";

// On a phone: the share sheet with the picture, so it goes straight to Instagram. Elsewhere (or if the phone
// cannot share files): a normal download
export default function ShareStoryButton({ src, className }: { src: string; className?: string }) {
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");

    async function share() {
        setBusy(true);
        setError("");
        try {
            const res = await fetch(src, { cache: "no-store" });
            if (!res.ok) {
                throw new Error(String(res.status));
            }
            const file = new File([await res.blob()], "ledig-i-dag.png", { type: "image/png" });
            if (navigator.canShare?.({ files: [file] })) {
                await navigator.share({ files: [file] });
            } else {
                const url = URL.createObjectURL(file);
                const a = document.createElement("a");
                a.href = url;
                a.download = file.name;
                document.body.append(a);
                a.click();
                a.remove();
                // The browser needs the address a moment longer to start the download
                setTimeout(() => URL.revokeObjectURL(url), 10_000);
            }
        } catch (e) {
            // Closing the share sheet is not an error
            if (!(e instanceof DOMException && e.name === "AbortError")) {
                setError("Bildet kunne ikke deles. Prøv «Last ned» under.");
            }
        } finally {
            setBusy(false);
        }
    }

    return (
        <>
            <button type="button" className={className} onClick={share} disabled={busy}>
                {busy ? "Lager bildet…" : "Del bildet"}
            </button>
            {error && <p role="alert">{error}</p>}
        </>
    );
}
