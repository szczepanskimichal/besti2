"use client";
import { useActionState, useState, type ChangeEvent } from "react";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { MaxSendBytes, shrinkImage } from "../profil/LogoUploadForm";
import { sendFeedbackAction } from "./actions";
import styles from "./page.module.css";

// Text and an optional screenshot; a big phone screenshot is made smaller in the browser before it is sent
export default function FeedbackForm({ page }: { page: string }) {
    const [state, formAction] = useActionState<FormState, FormData>(sendFeedbackAction, {});
    const [preparing, setPreparing] = useState(false);
    const [tooBig, setTooBig] = useState(false);

    async function handleFile(event: ChangeEvent<HTMLInputElement>) {
        const input = event.currentTarget;
        const file = input.files?.[0];
        if (!file || file.size <= MaxSendBytes / 2) {
            setTooBig(false);
            return;
        }
        setPreparing(true);
        try {
            const smaller = await shrinkImage(file);
            const transfer = new DataTransfer();
            transfer.items.add(smaller);
            input.files = transfer.files;
        } catch {
            // The browser could not read it: send the original and let the API answer
        } finally {
            setPreparing(false);
            setTooBig((input.files?.[0]?.size ?? 0) > MaxSendBytes);
        }
    }

    return (
        <form action={formAction} className={styles.form}>
            {state.error && <p className={styles.error} role="alert">{state.error}</p>}
            <input type="hidden" name="page" value={page}/>
            <label className={styles.field}>
                <span>Hva savner du, eller hva virker ikke?</span>
                <textarea name="text" required maxLength={2000} rows={6} defaultValue={state.values?.text}
                          placeholder="F.eks. Jeg vil gjerne kunne sende SMS-påminnelser."/>
            </label>
            <label className={styles.field}>
                <span>Skjermbilde (valgfritt)</span>
                <input name="file" type="file" accept="image/png,image/jpeg,image/webp" onChange={handleFile}/>
            </label>
            {tooBig && <p className={styles.error} role="alert">Bildet er for stort. Prøv et mindre skjermbilde.</p>}
            <SubmitButton className={styles.send} pendingText="Sender…" disabled={preparing || tooBig}>
                {preparing ? "Gjør bildet klart…" : "Send til BESTI"}
            </SubmitButton>
        </form>
    );
}
