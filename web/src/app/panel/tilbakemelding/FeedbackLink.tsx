"use client";
import Link from "next/link";
import { usePathname } from "next/navigation";
import styles from "./page.module.css";

// Under every panel page: a quiet way to tell BESTI what is missing (with the page it came from)
export default function FeedbackLink() {
    const path = usePathname();
    if (path.startsWith("/panel/tilbakemelding")) {
        return null;
    }
    return (
        <p className={styles.footerLink}>
            Mangler det noe?{" "}
            <Link href={`/panel/tilbakemelding?${new URLSearchParams({ fra: path })}`}>Gi oss tilbakemelding</Link>
        </p>
    );
}
