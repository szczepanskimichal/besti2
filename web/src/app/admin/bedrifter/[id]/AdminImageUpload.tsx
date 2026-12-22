"use client";
import { useActionState, useState, type ChangeEvent } from "react";
import { MaxSendBytes, shrinkImage } from "@/app/panel/profil/LogoUploadForm";
import { adminUploadImageAction } from "../../actions";
import type { FormState } from "@/lib/formState";
import styles from "../../admin.module.css";

// Photos up to this size are sent as they are; bigger ones are shrunk in the browser first (like in the panel)
const SmallEnoughBytes = 900 * 1024;

type Props = {
    id: string;
    kind: "logo" | "gallery";
    label: string;
};

// One upload row on the admin card: choose a picture, then send it to the same image service as the panel
export default function AdminImageUpload({ id, kind, label }: Props) {
    const [preparing, setPreparing] = useState(false);
    const [tooBig, setTooBig] = useState(false);
    const [state, formAction, isPending] = useActionState<FormState, FormData>(adminUploadImageAction, {});

    async function handleChange(event: ChangeEvent<HTMLInputElement>) {
        const input = event.currentTarget;
        const file = input.files?.[0];
        if (!file || file.size <= SmallEnoughBytes) {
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
            // The browser could not read the file; send the original and let the API answer
        } finally {
            setPreparing(false);
            setTooBig((input.files?.[0]?.size ?? 0) > MaxSendBytes);
        }
    }

    return (
        <form action={formAction} className={styles.mediaUpload}>
            <input type="hidden" name="id" value={id}/>
            <input type="hidden" name="kind" value={kind}/>
            <input type="file" name="image" accept="image/png,image/jpeg,image/webp" required onChange={handleChange}
                   aria-label={label}/>
            <button type="submit" className={styles.primaryButton} disabled={preparing || isPending || tooBig}>
                {preparing ? "Forbereder …" : isPending ? "Laster opp …" : label}
            </button>
            {tooBig && <p className={styles.error} role="alert">Bildet er for stort. Velg et bilde under 3,5 MB.</p>}
            {state.error && <p className={styles.error} role="alert">{state.error}</p>}
        </form>
    );
}
