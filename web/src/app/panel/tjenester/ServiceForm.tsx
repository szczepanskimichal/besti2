"use client";
import { useActionState } from "react";
import { priceTypeOptions } from "@/lib/priceTypes";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import styles from "./tjenester.module.css";
import GlassSelect from "@/components/GlassSelect/GlassSelect";

type ServiceFormProps = {
    className?: string;
    action: (previous: FormState, formData: FormData) => Promise<FormState>;
    // The saved service when editing; empty when adding a new one
    initial?: Record<string, string>;
    serviceId?: string;
    submitText: string;
    // The headings the firm already uses, offered while typing
    categories?: string[];
};
// One form for "Legg til" and "Rediger": on an error the message shows here and everything typed stays
export default function ServiceForm({ className, action, initial = {}, serviceId, submitText, categories = [] }: ServiceFormProps) {
    const [state, formAction] = useActionState<FormState, FormData>(action, {});
    const value = (field: string, fallback = "") => state.values?.[field] ?? initial[field] ?? fallback;
    return (
        <form action={formAction} className={className ? `${styles.form} ${className}` : styles.form}>
            {state.error && (
                <p className={styles.error} role="alert">
                    {state.error}
                </p>
            )}
            {serviceId && <input type="hidden" name="serviceId" value={serviceId} />}
            <label className={styles.field}>
                Navn
                <input name="name" required maxLength={200} defaultValue={value("name")} />
            </label>
            <label className={styles.field}>
                Kategori (valgfritt)
                <input name="category" maxLength={60} list={`kategorier-${serviceId ?? "ny"}`} autoComplete="off"
                       placeholder="F.eks. Vipper, Bryn eller Negler" defaultValue={value("category")} />
                <datalist id={`kategorier-${serviceId ?? "ny"}`}>
                    {categories.map((c) => <option key={c} value={c}/>)}
                </datalist>
                <small className={styles.fieldHint}>
                    Tjenester med samme kategori vises samlet under en overskrift på siden deres.
                </small>
            </label>
            <label className={styles.field}>
                Beskrivelse (valgfritt)
                <textarea name="description" maxLength={500} rows={3} defaultValue={value("description")} />
            </label>
            <label className={styles.field}>
                Hvor lenge varer timen? (minutter)
                <input name="durationMinutes" type="number" required min={5} max={480} step={5}
                       defaultValue={value("durationMinutes", "30")} />
            </label>
            <label className={styles.field}>
                Pristype
                {/* key: the list only takes a new defaultValue when it is created again */}
                <GlassSelect key={value("priceType", "FastPris")} name="priceType"
                             defaultValue={value("priceType", "FastPris")} options={priceTypeOptions}/>
            </label>
            <label className={styles.field}>
                Pris i NOK (tom ved pris etter avtale)
                <input name="priceNok" type="number" min={0} step={1} defaultValue={value("priceNok")} />
            </label>
            {/* Kurs and group classes: more than 1 = customers book a place on the course dates the business adds */}
            <label className={styles.field}>
                Maks deltakere
                <input name="maxParticipants" type="number" required min={1} max={50} step={1}
                       defaultValue={value("maxParticipants", "1")} />
                <small className={styles.fieldHint}>
                    1 = vanlig time. Mer enn 1 = kurs eller gruppetime: kundene bestiller plass på kursdatoer du legger inn.
                </small>
            </label>
            {/* Craftsmen, gardeners and cleaners go to the customer: the booking then asks for the address */}
            <label className={styles.checkField}>
                <input type="checkbox" name="atCustomer" defaultChecked={value("atCustomer") === "on"}/>
                <span>
                    Vi kommer til deg
                    <small>Kunden skriver adressen der jobben skal gjøres når de bestiller.</small>
                </span>
            </label>
            <SubmitButton className={styles.primaryButton} pendingText="Lagrer…">
                {submitText}
            </SubmitButton>
        </form>
    );
}