"use client";
import { useActionState } from "react";
import NextLink from "next/link";
import { createBookingAction } from "./actions";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import styles from "./page.module.css";

type BookingFormProps = {
    businessSlug: string;
    serviceId: string;
    employeeId: string;
    startUtc: string;
    date: string;
    fullName: string | null;
    email: string;
    phone: string | null; // from "Min profil"
    units: number;
    businessName: string;
    offersOn: boolean; // the customer already gets offers from this business
    source?: string; // "Hvor kommer kundene fra?"
    tipsCode?: string; // "Tips en venn": the code from a friend's share link
    extraServiceIds?: string[]; // "Legg til en tjeneste til": done right after, same employee
    atCustomer: boolean; // "Vi kommer til deg": ask where the job is done
    courseDateId?: string; // kurs: the place is booked on this course date
};
// The booking form: on an error (e.g. the time was just taken) the phone, note and consent stay
export default function BookingForm({ businessSlug, serviceId, employeeId, startUtc, date, units, fullName, email, phone, businessName, offersOn, source, tipsCode, atCustomer, courseDateId, extraServiceIds }: BookingFormProps) {
    const [state, formAction] = useActionState<FormState, FormData>(createBookingAction, {});
    const value = (field: string, fallback = "") => state.values?.[field] ?? fallback;

    return (
        <form action={formAction} className={styles.form}>
            {state.error && (
                <p className={styles.error} role="alert">
                    {state.error}
                </p>
            )}
            <p className={styles.muted}>Bestiller som <strong>{fullName}</strong> ({email})</p>
            <input type="hidden" name="businessSlug" value={businessSlug}/>
            <input type="hidden" name="serviceId" value={serviceId}/>
            <input type="hidden" name="employeeId" value={employeeId}/>
            <input type="hidden" name="startUtc" value={startUtc}/>
            <input type="hidden" name="date" value={date}/>
            <input type="hidden" name="units" value={units}/>
            {source && <input type="hidden" name="source" value={source}/>}
            {tipsCode && <input type="hidden" name="tipsCode" value={tipsCode}/>}
                {extraServiceIds && extraServiceIds.length > 0 && <input type="hidden" name="extraServiceIds" value={extraServiceIds.join(",")}/>}
            {courseDateId && <input type="hidden" name="courseDateId" value={courseDateId}/>}
            <label className={styles.field}>
                Telefon
                <input name="customerPhone" type="tel" inputMode="tel" required maxLength={20}
                       autoComplete="tel" pattern="\+?[0-9 ]{8,20}" placeholder="912 34 567"
                       title="Bare tall, mellomrom og +, minst 8 sifre"
                       defaultValue={value("customerPhone", phone ?? "")}/>
            </label>
            {atCustomer && (
                <label className={styles.field}>
                    Adresse for oppdraget
                    <input name="visitAddress" required minLength={5} maxLength={200} autoComplete="street-address"
                           placeholder="Gate og nummer, postnummer og sted" defaultValue={value("visitAddress")}/>
                    <small className={styles.fieldHint}>{businessName} kommer hit. Bare bedriften ser adressen.</small>
                </label>
            )}
            <label className={styles.field}>
                Melding til bedriften (valgfritt)
                <textarea name="note" maxLength={500} rows={3}
                          placeholder="F.eks. «Jeg har langt hår»" defaultValue={value("note")}/>
            </label>
            {/* Markedsføringsloven § 15: never ticked in advance, and only for this one business */}
            {offersOn ? (
                <p className={styles.muted}>
                    Du får tilbud fra {businessName} på e-post. Endre det i{" "}
                    <NextLink href="/min-besti/profil#tilbud">Min BESTI</NextLink>.
                </p>
            ) : (
                <label className={styles.offers}>
                    <input type="checkbox" name="offers" defaultChecked={value("offers") === "on"}/>
                    <span>
                        Ja, {businessName} kan sende meg tilbud på e-post. Høyst to i måneden, og du kan melde
                        deg av når som helst.
                    </span>
                </label>
            )}
            <p className={styles.muted}>
                Ved å bestille godtar du <NextLink href="/vilkar">vilkårene</NextLink> og
                bekrefter at du har lest <NextLink href="/personvern">personvernerklæringen</NextLink>.
            </p>
            <SubmitButton className={styles.primaryButton} pendingText="Bestiller…">
                {courseDateId ? "Bekreft plassen" : "Bekreft bestilling"}
            </SubmitButton>
        </form>
    );
}