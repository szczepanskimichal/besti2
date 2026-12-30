"use client";
import { useActionState } from "react";
import NextLink from "next/link";
import type { FormState } from "@/lib/formState";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { takeOverAction } from "./actions";
import styles from "../registrer-bedrift/page.module.css";

// Only a password and the agreement (and the phone number, when BESTI did not have it): everything else is filled in
export default function TakeOverForm({ code, email, needsPhone = false }: { code: string; email: string; needsPhone?: boolean }) {
    const [state, formAction] = useActionState<FormState, FormData>(takeOverAction, {});
    return (
        <form action={formAction} className={styles.form}>
            {state.error && (
                <p className={styles.error} role="alert">
                    {state.error}
                </p>
            )}
            <input type="hidden" name="kode" value={code}/>
            <label className={styles.field}>
                E-post for innlogging
                <input name="email" type="email" value={email} readOnly autoComplete="username"/>
            </label>
            {needsPhone && (
                <>
                    <label className={styles.field}>
                        Telefon til bedriften
                        <input name="phone" type="tel" required maxLength={20} autoComplete="tel"
                               defaultValue={state.values?.phone ?? ""}/>
                    </label>
                    <p className={styles.hint}>Vises på siden, så kundene kan ringe dere.</p>
                </>
            )}
            <label className={styles.field}>
                Velg passord
                <input name="password" type="password" required minLength={6} autoComplete="new-password"/>
            </label>
            <p className={styles.hint}>Minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.</p>
            <label className={styles.checkbox}>
                <input type="checkbox" name="businessUse" required defaultChecked={state.values?.businessUse === "on"}/>
                <span>
                    Jeg driver næringsvirksomhet og tar over siden som næringsdrivende, ikke som privatperson.
                    Det gjelder også uten organisasjonsnummer.
                </span>
            </label>
            <label className={styles.checkbox}>
                <input type="checkbox" name="acceptDataProcessing" required
                       defaultChecked={state.values?.acceptDataProcessing === "on"}/>
                <span>
                    Jeg godtar <NextLink href="/vilkar">vilkårene</NextLink>, også{" "}
                    <NextLink href="/vilkar#databehandleravtale">databehandleravtalen</NextLink>, og bekrefter at
                    jeg har lest <NextLink href="/personvern">personvernerklæringen</NextLink>, og at bedriften ikke
                    tilbyr <NextLink href="/vilkar#forbudte-tjenester">forbudte tjenester</NextLink> (for eksempel
                    seksuelle tjenester, narkotika eller vold).
                </span>
            </label>
            <SubmitButton className={styles.primaryButton} pendingText="Tar over…">
                <CrystalIcon name="stjerne"/>Ta over siden
            </SubmitButton>
        </form>
    );
}
