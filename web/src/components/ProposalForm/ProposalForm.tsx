"use client";
import { useActionState } from "react";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { sendProposalAction } from "@/app/forslag/actions";
import type { FormState } from "@/lib/formState";
import form from "@/app/registrer-bedrift/page.module.css";
import styles from "./ProposalForm.module.css";

type Props = {
    // Which page it is on (saved with the request, and decides the Umami event on the thank-you page)
    source: "for-bedrifter" | "registrer-bedrift";
    // Where on the page: counted with the event
    place?: "topp" | "midt" | "bunn" | "sticky" | "forside";
    id?: string;
};

// "Få et forslag gratis": a name and one way to reach them instead of a sign-up. BESTI makes the page from Instagram or the website
// and sends a preview link; the business only says yes
export default function ProposalForm({ source, place = "midt", id }: Props) {
    const [state, formAction] = useActionState<FormState, FormData>(sendProposalAction, {});
    const value = (field: string) => state.values?.[field] ?? "";
    const prefix = id ?? `forslag-${source}`;

    return (
        <form action={formAction} className={`${form.form} ${styles.card}`} id={id}>
            <div className={styles.heading}>
                <CrystalIcon name="stjerne"/>
                <h2 className={styles.title}>Få en ferdig bookingside – gratis, uten å fylle ut noe</h2>
            </div>
            <input type="hidden" name="source" value={source}/>
            <input type="hidden" name="plass" value={place}/>
            {state.error && <p className={form.error} role="alert">{state.error}</p>}

            <label className={form.field}>
                Bedriftsnavn
                <input name="businessName" required maxLength={200} autoComplete="organization" defaultValue={value("businessName")}/>
            </label>
            <label className={form.field}>
                Instagram, telefon eller e-post
                <input name="contact" required maxLength={256} autoComplete="off" placeholder="@salongen, 912 34 567 eller e-post"
                       defaultValue={value("contact")}/>
            </label>
            <label className={form.field}>
                <span>Organisasjonsnummer <span className={styles.optional}>(valgfritt)</span></span>
                <input name="orgNumber" inputMode="numeric" maxLength={11} placeholder="9 siffer" defaultValue={value("orgNumber")}/>
            </label>
            {/* Hidden from people (and screen readers): only robots fill it in */}
            <div className={styles.trap} aria-hidden="true">
                <label htmlFor={`${prefix}-website`}>Nettsted</label>
                <input id={`${prefix}-website`} name="website" tabIndex={-1} autoComplete="off" defaultValue=""/>
            </div>

            <p className={form.hint}>
                Vi finner bildene og tjenestene deres, lager siden og sender dere en lenke. Gratis, uten binding.
            </p>
            <SubmitButton className={form.primaryButton} pendingText="Sender …">Send meg et forslag</SubmitButton>
        </form>
    );
}
