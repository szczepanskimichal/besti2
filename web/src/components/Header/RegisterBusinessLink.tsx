"use client";
import NextLink from "next/link";
import { usePathname } from "next/navigation";

// "For bedrifter" in the header: the page that shows businesses what they get. Hidden on that page and on
// the sign-up page, where it would only lead back
export default function RegisterBusinessLink({ className }: { className: string }) {
    const path = usePathname();
    if (path === "/for-bedrifter" || path === "/registrer-bedrift") {
        return null;
    }
    return <NextLink href="/for-bedrifter" className={className}>For bedrifter</NextLink>;
}
