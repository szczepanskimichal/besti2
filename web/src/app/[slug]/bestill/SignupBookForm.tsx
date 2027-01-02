"use client";
import { useActionState } from "react";
import NextLink from "next/link";
import GoogleButton from "@/components/GoogleButton/GoogleButton";
import { GOOGLE_LOGIN_ENABLED } from "@/lib/site";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import type { FormState } from "@/lib/formState";
import { registerAndBookAction } from "./actions";
import styles from "./page.module.css";

type Props = {
    businessSlug: string;
    serviceId: string;
    employeeId: string;
    startUtc: string;
    units: number;
    businessName: string;
    atCustomer: boolean; // "Vi kommer til deg": ask where the job is done
    source?: string;
    tipsCode?: string;
    extraServiceIds?: string[]; // "Legg til en tjeneste til"
    next: string; // back to this time after Google or "Logg inn"
};

// Not logged in after picking a time: name, phone, e-mail and password right here, no trip to another page.
// The click in the e-mail books the time, so nobody has to find it again (Google and "Logg inn" still work)
export default function SignupBookForm({ businessSlug, serviceId, employeeId, startUtc, units, businessName, atCustomer, source, tipsCode, extraServiceIds, next }: Props) {
    const [state, formAction] = useActionState<FormState, FormData>(registerAndBookAction, {});
    const value = (field: string) => state.values?.[field] ?? "";
    const back = encodeURIComponent(next);

    return (
        <div className={styles.signupBook}>
            <p className={styles.loginToBookTitle}>Siste steg: dine opplysninger</p>
            <p className={styles.muted}>
                Du får en gratis BESTI-konto med bekreftelse, påminnelse og avbestilling. Vi sender deg en e-post:
                klikk på lenken, så er timen bestilt.
            </p>
            {GOOGLE_LOGIN_ENABLED && (
                <>
                    <GoogleButton next={next} signup event="bestill-google"/>
                    <p className={styles.signupOr}>eller</p>
                </>
            )}
            <form action={formAction} className={styles.form}>
                {state.error && <p className={styles.error} role="alert">{state.error}</p>}
                <input type="hidden" name="businessSlug" value={businessSlug}/>
                <input type="hidden" name="serviceId" value={serviceId}/>
                <input type="hidden" name="employeeId" value={employeeId}/>
                <input type="hidden" name="startUtc" value={startUtc}/>
                <input type="hidden" name="units" value={units}/>
                {source && <input type="hidden" name="source" value={source}/>}
                {tipsCode && <input type="hidden" name="tipsCode" value={tipsCode}/>}
                {extraServiceIds && extraServiceIds.length > 0 && <input type="hidden" name="extraServiceIds" value={extraServiceIds.join(",")}/>}
                <label className={styles.field}>
                    Fullt navn
                    <input name="fullName" required maxLength={100} autoComplete="name" defaultValue={value("fullName")}/>
                </label>
                <label className={styles.field}>
                    Telefon
                    <input name="phone" type="tel" inputMode="tel" required maxLength={20} autoComplete="tel"
                           pattern="\+?[0-9 ]{8,20}" placeholder="912 34 567"
                           title="Bare tall, mellomrom og +, minst 8 sifre" defaultValue={value("phone")}/>
                </label>
                <label className={styles.field}>
                    E-post
                    <input name="email" type="email" required maxLength={250} autoComplete="email"
                           defaultValue={value("email")}/>
                </label>
                <label className={styles.field}>
                    Velg passord
                    <input name="password" type="password" required minLength={6} autoComplete="new-password"/>
                    <small className={styles.fieldHint}>Minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.</small>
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
                    <textarea name="note" maxLength={500} rows={2} placeholder="F.eks. «Jeg har langt hår»"
                              defaultValue={value("note")}/>
                </label>
                {/* Markedsføringsloven § 15: never ticked in advance, and only for this one business */}
                <label className={styles.offers}>
                    <input type="checkbox" name="offers" defaultChecked={value("offers") === "on"}/>
                    <span>
                        Ja, {businessName} kan sende meg tilbud på e-post. Høyst to i måneden, og du kan melde deg av
                        når som helst.
                    </span>
                </label>
                <p className={styles.muted}>
                    Ved å bestille godtar du <NextLink href="/vilkar">vilkårene</NextLink> og bekrefter at du har
                    lest <NextLink href="/personvern">personvernerklæringen</NextLink>.
                </p>
                <SubmitButton className={styles.primaryButton} pendingText="Sender…">
                    Bestill timen
                </SubmitButton>
            </form>
            <NextLink href={`/logg-inn?neste=${back}`} className={styles.loginToBookSecondary}
                      data-umami-event="bestill-logg-inn">
                Har du konto? Logg inn
            </NextLink>
        </div>
    );
}
