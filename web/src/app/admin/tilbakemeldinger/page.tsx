import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { getAdminFeedback } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatTime } from "@/lib/format";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { feedbackHandledAction } from "../actions";
import styles from "../admin.module.css";

export const metadata: Metadata = { title: "Tilbakemeldinger" };

// "Gi oss tilbakemelding" from the businesses: open ones first. Each one also came by e-mail to post@
export default async function AdminFeedbackPage() {
    const token = await getToken();
    const items = token ? await getAdminFeedback(token) : null;
    if (!items) {
        notFound();
    }
    const open = items.filter((i) => !i.handledUtc).length;

    return (
        <>
            <h1 className={styles.title}>Tilbakemeldinger</h1>
            <p className={styles.muted}>{open === 0 ? "Ingen ubehandlede." : `${open} ubehandlede.`} Svar på e-post til bedriften.</p>
            <ul className={styles.list}>
                {items.map((item) => (
                    <li key={item.id} id={`t-${item.id}`} className={styles.card}>
                        <div className={styles.cardHeader}>
                            <Link href={`/admin/bedrifter/${item.businessId}`} className={styles.name}>{item.businessName}</Link>
                            <span className={styles.muted}>{formatDate(item.createdUtc)} kl. {formatTime(item.createdUtc)}</span>
                        </div>
                        <p className={styles.muted}>
                            <a href={`mailto:${item.fromEmail}?subject=${encodeURIComponent("Takk for tilbakemeldingen")}`}>{item.fromEmail}</a>
                            {item.page && <> · fra {item.page}</>}
                            {item.handledUtc && <> · behandlet {formatDate(item.handledUtc)}</>}
                        </p>
                        <p style={{ whiteSpace: "pre-wrap" }}>{item.text}</p>
                        {item.hasScreenshot && (
                            <a href={`/admin/tilbakemeldinger/bilde/${item.id}`} target="_blank" rel="noopener noreferrer">
                                {/* eslint-disable-next-line @next/next/no-img-element -- a private image behind the admin login */}
                                <img src={`/admin/tilbakemeldinger/bilde/${item.id}`} alt="Skjermbilde fra bedriften"
                                     style={{ maxWidth: "100%", maxHeight: 360, borderRadius: 12 }}/>
                            </a>
                        )}
                        <form action={feedbackHandledAction}>
                            <input type="hidden" name="id" value={item.id}/>
                            {item.handledUtc && <input type="hidden" name="angre" value="1"/>}
                            <SubmitButton className={styles.filter} pendingText="Lagrer…">
                                {item.handledUtc ? "Åpne igjen" : "Marker som behandlet"}
                            </SubmitButton>
                        </form>
                    </li>
                ))}
            </ul>
        </>
    );
}
