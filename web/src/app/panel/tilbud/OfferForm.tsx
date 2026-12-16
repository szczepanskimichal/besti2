"use client";
import { useActionState, useState } from "react";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { sendOfferAction } from "./actions";
import loyalty from "../stempelkort/page.module.css";
import styles from "./page.module.css";

type OfferFormProps = {
    businessName: string;
    subscribers: number;
    canSend: boolean;
    today: string; // yyyy-mm-dd in Oslo
    lastDay: string; // the latest "Gjelder til"
};

function formatUntil(date: string): string {
    const [y, m, d] = date.split("-").map(Number);
    return new Date(Date.UTC(y, m - 1, d)).toLocaleDateString("nb-NO", { day: "numeric", month: "long", year: "numeric", timeZone: "UTC" });
}

// Write on the left, see the e-mail on the right (under it on a phone), then send to everyone who said yes
export default function OfferForm({ businessName, subscribers, canSend, today, lastDay }: OfferFormProps) {
    const [state, formAction] = useActionState<FormState, FormData>(sendOfferAction, {});
    const [title, setTitle] = useState(state.values?.title ?? "");
    const [text, setText] = useState(state.values?.text ?? "");
    const [until, setUntil] = useState(state.values?.validUntil ?? "");

    return (
        <div className={styles.layout}>
            <form action={formAction} className={styles.form}>
                {state.error && <p className={loyalty.error} role="alert">{state.error}</p>}
                <label className={loyalty.field}>
                    Overskrift
                    <input name="title" required minLength={3} maxLength={80} value={title}
                           onChange={(e) => setTitle(e.target.value)} placeholder="F.eks. «20 % på farge torsdag»"
                           className={styles.input}/>
                </label>
                <label className={loyalty.field}>
                    Tilbudet
                    <span className={loyalty.fieldHint}>Skriv hva det gjelder, prisen og hvordan kunden bestiller.</span>
                    <textarea name="text" required minLength={10} maxLength={1000} rows={6} value={text}
                              onChange={(e) => setText(e.target.value)} className={styles.textarea}
                              placeholder="F.eks. «Torsdag 14. januar får du 20 % på all farge. Vanlig pris fra 990 kr, nå fra 792 kr. Bestill på nett.»"/>
                </label>
                <label className={loyalty.field}>
                    Gjelder til og med (valgfritt)
                    <input name="validUntil" type="date" min={today} max={lastDay} value={until}
                           onChange={(e) => setUntil(e.target.value)} className={styles.input}/>
                </label>
                <p className={loyalty.small}>
                    Skriver du en førpris («før 990 kr»), må det være den laveste prisen du har tatt de siste 30
                    dagene. Tilbudet går bare til kunder som selv har sagt ja, høyst to ganger i måneden.
                </p>
                <SubmitButton className={loyalty.saveButton} pendingText="Sender …" disabled={!canSend}>
                    Send til {subscribers} {subscribers === 1 ? "kunde" : "kunder"}
                </SubmitButton>
            </form>

            <section className={styles.preview} aria-label="Slik ser e-posten ut">
                <p className={styles.previewLabel}>Slik ser e-posten ut</p>
                <p className={styles.previewSubject}>Tilbud fra {businessName}: {title || "Overskrift"}</p>
                <div className={styles.previewBody}>
                    <p className={styles.previewTitle}>{title || "Overskrift"}</p>
                    <p className={styles.previewText}>{text || "Teksten om tilbudet kommer her."}</p>
                    {until && <p>Gjelder til og med {formatUntil(until)}.</p>}
                    <p className={styles.previewButton}>Bestill time</p>
                    <p className={styles.previewSmall}>
                        Du får denne e-posten fordi du har sagt ja til tilbud fra {businessName} på BESTI. Meld deg av her.
                    </p>
                </div>
            </section>
        </div>
    );
}
