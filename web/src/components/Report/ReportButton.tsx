"use client";
import { useId, useState, useTransition } from "react";
import { REPORT_REASONS, type ReportKind } from "@/lib/types";
import { reportAction } from "./actions";
import styles from "./ReportButton.module.css";

// "Rapporter": a small link under a review or a message. It opens a short form (what is wrong + optional words),
// and the report goes to BESTI. Nobody else is told who reported it
export default function ReportButton({ kind, targetId, side = "me", className }: {
    kind: ReportKind;
    targetId: string;
    side?: "me" | "panel";
    className?: string;
}) {
    const id = useId();
    const [open, setOpen] = useState(false);
    const [reason, setReason] = useState("");
    const [details, setDetails] = useState("");
    const [error, setError] = useState<string | null>(null);
    const [sent, setSent] = useState(false);
    const [pending, startTransition] = useTransition();

    if (sent) {
        return <p className={styles.thanks} role="status">Takk! BESTI ser på rapporten så snart som mulig.</p>;
    }

    function send() {
        if (!reason) {
            setError("Velg hva som er galt.");
            return;
        }
        setError(null);
        startTransition(async () => {
            const result = await reportAction(side, kind, targetId, reason, details);
            if (result.ok) {
                setSent(true);
            } else {
                setError(result.message);
            }
        });
    }

    return (
        <div className={className}>
            <button type="button" className={styles.link} aria-expanded={open} aria-controls={id}
                    onClick={(e) => { e.stopPropagation(); setOpen(!open); }}>
                Rapporter
            </button>
            {open && (
                <div id={id} className={styles.box} onClick={(e) => e.stopPropagation()}>
                    <p className={styles.title}>Hva er galt?</p>
                    <div className={styles.reasons} role="radiogroup" aria-label="Hva er galt?">
                        {REPORT_REASONS.map((r) => (
                            <label key={r.key} className={reason === r.key ? `${styles.reason} ${styles.picked}` : styles.reason}>
                                <input type="radio" name={`${id}-reason`} value={r.key} checked={reason === r.key}
                                       onChange={() => setReason(r.key)}/>
                                {r.label}
                            </label>
                        ))}
                    </div>
                    <textarea className={styles.details} rows={2} maxLength={500} value={details}
                              aria-label="Fortell kort hva som er galt (valgfritt)"
                              placeholder="Fortell kort hva som er galt (valgfritt)"
                              onChange={(e) => setDetails(e.target.value)}/>
                    {error && <p className={styles.error} role="alert">{error}</p>}
                    <div className={styles.buttons}>
                        <button type="button" className={styles.send} onClick={send} disabled={pending}>
                            {pending ? "Sender…" : "Send rapport"}
                        </button>
                        <button type="button" className={styles.cancel} onClick={() => setOpen(false)}>Avbryt</button>
                    </div>
                    <p className={styles.note}>Rapporten går til BESTI. Den du rapporterer får ikke vite hvem som sendte den.</p>
                </div>
            )}
        </div>
    );
}
