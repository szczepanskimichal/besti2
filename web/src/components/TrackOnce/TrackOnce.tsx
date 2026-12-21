"use client";
import { useEffect } from "react";
import { track } from "@/lib/track";

// Counts one Umami event when the page is shown (e.g. "reg-ferdig" after a business sign-up). Draws nothing
export default function TrackOnce({ event, data }: { event: string; data?: Record<string, string> }) {
    const key = JSON.stringify(data ?? {});
    useEffect(() => {
        // Umami loads after the page: try again shortly if it is not there yet
        const umami = () => (window as unknown as { umami?: unknown }).umami;
        if (umami()) {
            track(event, JSON.parse(key));
            return;
        }
        const timer = window.setTimeout(() => track(event, JSON.parse(key)), 2500);
        return () => window.clearTimeout(timer);
    }, [event, key]);
    return null;
}
