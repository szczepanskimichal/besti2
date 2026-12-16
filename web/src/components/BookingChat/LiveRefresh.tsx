"use client";
import { useEffect } from "react";
import { useRouter } from "next/navigation";

// The chat asks the server again every few seconds while the tab is visible, so an answer shows by itself.
// A phone in the pocket costs nothing
export default function LiveRefresh({ everyMs = 8000 }: { everyMs?: number }) {
    const router = useRouter();

    useEffect(() => {
        let timer: ReturnType<typeof setInterval> | undefined;
        const start = () => {
            if (timer === undefined) {
                timer = setInterval(() => router.refresh(), everyMs);
            }
        };
        const stop = () => {
            clearInterval(timer);
            timer = undefined;
        };
        const onVisibility = () => {
            if (document.visibilityState === "visible") {
                router.refresh();
                start();
            } else {
                stop();
            }
        };
        if (document.visibilityState === "visible") {
            start();
        }
        document.addEventListener("visibilitychange", onVisibility);
        return () => {
            stop();
            document.removeEventListener("visibilitychange", onVisibility);
        };
    }, [router, everyMs]);

    return null;
}
