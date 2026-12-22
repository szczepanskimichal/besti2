import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { getAdminProposals } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatTime } from "@/lib/format";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { proposalHandledAction } from "../actions";
import styles from "../admin.module.css";

export const metadata: Metadata = { title: "Forslag" };

// A typed link without https:// still opens as a web address
function toHref(link: string) {
    return /^https?:\/\//i.test(link) ? link : `https://${link.replace(/^@/, "instagram.com/")}`;
}

// "Få et forslag gratis" from /for-bedrifter and /registrer-bedrift: open ones first. Each one also came to post@
export default async function AdminProposalsPage() {
    const token = await getToken();
    const items = token ? await getAdminProposals(token) : null;
    if (!items) {
        notFound();
    }
    const open = items.filter((i) => !i.handledUtc).length;

    return (
        <>
            <h1 className={styles.title}>Forslag</h1>
            <p className={styles.muted}>
                {open === 0 ? "Ingen ubehandlede." : `${open} ubehandlede.`} Lag siden i «Sett opp bedrift», legg inn bilder,
                og send forhåndsvisningslenken. Slettes automatisk etter 90 dager.
            </p>
            <ul className={styles.list}>
                {items.map((item) => {
                    const setup = `/admin/bedrifter/ny?${new URLSearchParams({ navn: item.businessName, ...(item.orgNumber ? { orgnr: item.orgNumber } : {}) })}`;
                    const isInstagram = item.contact.startsWith("@") || item.contact.toLowerCase().includes("instagram.com/");
                    const isEmail = !isInstagram && item.contact.includes("@");
                    return (
                        <li key={item.id} id={`f-${item.id}`} className={styles.card}>
                            <div className={styles.cardHeader}>
                                <strong className={styles.name}>{item.businessName}</strong>
                                <span className={styles.muted}>{formatDate(item.createdUtc)} kl. {formatTime(item.createdUtc)}</span>
                            </div>
                            <p className={styles.muted}>
                                <a href={isInstagram ? toHref(item.contact) : isEmail ? `mailto:${item.contact}` : `tel:${item.contact.replace(/\s/g, "")}`}
                                   target={isInstagram ? "_blank" : undefined} rel={isInstagram ? "noopener noreferrer" : undefined}>{item.contact}</a>
                                {item.orgNumber && <> · org.nr. {item.orgNumber}</>}
                                {item.source && <> · fra /{item.source}</>}
                                {item.handledUtc && <> · behandlet {formatDate(item.handledUtc)}</>}
                            </p>
                            {item.link && (
                                <p className={styles.previewLink}>
                                    <a href={toHref(item.link)} target="_blank" rel="noopener noreferrer">{item.link}</a>
                                </p>
                            )}
                            <div className={styles.actions}>
                                <Link href={setup} className={styles.primaryButton}>Sett opp bedrift</Link>
                                <form action={proposalHandledAction}>
                                    <input type="hidden" name="id" value={item.id}/>
                                    {item.handledUtc && <input type="hidden" name="angre" value="1"/>}
                                    <SubmitButton className={styles.filter} pendingText="Lagrer…">
                                        {item.handledUtc ? "Åpne igjen" : "Behandlet"}
                                    </SubmitButton>
                                </form>
                            </div>
                        </li>
                    );
                })}
            </ul>
        </>
    );
}
