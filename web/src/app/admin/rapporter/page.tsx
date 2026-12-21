import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { getAdminReports } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatTime } from "@/lib/format";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { removeReportedAction, reportHandledAction } from "../actions";
import styles from "../admin.module.css";

export const metadata: Metadata = { title: "Rapporter" };

// "Rapporter" from customers and businesses: open ones first. Each one also came by e-mail to post@.
// "Fjern" hides a review or deletes a message (a copy of the text stays here until 180 days after it is handled)
export default async function AdminReportsPage() {
    const token = await getToken();
    const items = token ? await getAdminReports(token) : null;
    if (!items) {
        notFound();
    }
    const open = items.filter((i) => !i.handledUtc).length;

    return (
        <>
            <h1 className={styles.title}>Rapporter</h1>
            <p className={styles.muted}>
                {open === 0 ? "Ingen ubehandlede." : `${open} ubehandlede.`} Se på hver rapport så snart som mulig.
            </p>
            {items.length === 0 && <p className={styles.muted}>Ingen rapporter ennå.</p>}
            <ul className={styles.list}>
                {items.map((item) => (
                    <li key={item.id} id={`r-${item.id}`} className={styles.card}>
                        <div className={styles.cardHeader}>
                            <span className={styles.name}>{item.kind}: {item.reason}</span>
                            <span className={styles.muted}>{formatDate(item.createdUtc)} kl. {formatTime(item.createdUtc)}</span>
                        </div>
                        <p className={styles.muted}>
                            Skrevet av {item.authorLabel}
                            {item.businessName && <> · {item.businessName}</>}
                            {item.link && <> · <Link href={item.link}>Se på siden</Link></>}
                        </p>
                        <p style={{ whiteSpace: "pre-wrap" }}>«{item.contentText}»</p>
                        {item.details && <p className={styles.muted}>Beskrivelse: {item.details}</p>}
                        <p className={styles.muted}>
                            Rapportert av <a href={`mailto:${item.reporterEmail}?subject=${encodeURIComponent("Rapporten din til BESTI")}`}>{item.reporterEmail}</a>
                            {item.handledUtc && <> · behandlet {formatDate(item.handledUtc)}</>}
                            {item.contentRemovedUtc && <> · innholdet er fjernet</>}
                        </p>
                        <div style={{ display: "flex", gap: "0.5rem", flexWrap: "wrap" }}>
                            {!item.contentRemovedUtc && (
                                <form action={removeReportedAction}>
                                    <input type="hidden" name="id" value={item.id}/>
                                    <SubmitButton className={styles.dangerButton} pendingText="Fjerner…">
                                        {item.kind === "Vurdering" ? "Skjul vurderingen" : "Slett meldingen"}
                                    </SubmitButton>
                                </form>
                            )}
                            <form action={reportHandledAction}>
                                <input type="hidden" name="id" value={item.id}/>
                                {item.handledUtc && <input type="hidden" name="angre" value="1"/>}
                                <SubmitButton className={styles.filter} pendingText="Lagrer…">
                                    {item.handledUtc ? "Åpne igjen" : "Marker som behandlet"}
                                </SubmitButton>
                            </form>
                        </div>
                    </li>
                ))}
            </ul>
        </>
    );
}
