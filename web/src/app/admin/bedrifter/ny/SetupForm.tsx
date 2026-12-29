"use client";
import { useActionState, useRef, useState } from "react";
import { categoryOptionGroups } from "@/lib/categories";
import { referralSources } from "@/lib/referralSources";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import GlassSelect from "@/components/GlassSelect/GlassSelect";
import { setupBusinessAction } from "../../actions";
import form from "../../../registrer-bedrift/page.module.css";
import styles from "../../admin.module.css";

const example = "Klipp:\nHerreklipp; 30; 450\nDameklipp; 45; 690\nFarge:\nFarge og klipp; 1 t 30 min; fra 1 290\nKonsultasjon; 15; etter avtale";

// The same fields as the sign-up, without login and password, plus the price list pasted as lines
type Props = {
    // Filled in before the first send (e.g. from a "Få et forslag gratis" request)
    initial?: Record<string, string>;
};

export default function SetupForm({ initial }: Props) {
    const [state, formAction] = useActionState<FormState, FormData>(setupBusinessAction, {});
    const value = (field: string) => state.values?.[field] ?? initial?.[field] ?? "";
    const formRef = useRef<HTMLFormElement>(null);
    const [registry, setRegistry] = useState<{ message: string; ok: boolean } | null>(null);
    const [looking, setLooking] = useState(false);

    // "Hent fra Brønnøysund": the same lookup as on /registrer-bedrift
    async function fillFromRegistry() {
        const element = formRef.current;
        const orgNumber = (element?.elements.namedItem("orgNumber") as HTMLInputElement | null)?.value.replace(/\s/g, "") ?? "";
        if (!/^\d{9}$/.test(orgNumber)) {
            setRegistry({ ok: false, message: "Skriv inn de 9 sifrene i organisasjonsnummeret først." });
            return;
        }
        setLooking(true);
        try {
            const res = await fetch(`/registrer-bedrift/brreg?orgnr=${orgNumber}`, { cache: "no-store" });
            const body = await res.json();
            if (!res.ok) {
                setRegistry({ ok: false, message: body.message });
                return;
            }
            for (const [field, text] of [["businessName", body.name], ["address", body.address],
                ["postalCode", body.postalCode], ["city", body.city]] as const) {
                const input = element?.elements.namedItem(field) as HTMLInputElement | null;
                if (input && text) input.value = text;
            }
            setRegistry({ ok: true, message: "Hentet fra Brønnøysund. Sjekk adressen til salongen." });
        } catch {
            setRegistry({ ok: false, message: "Brønnøysundregistrene svarer ikke akkurat nå. Fyll ut feltene selv." });
        } finally {
            setLooking(false);
        }
    }

    return (
        <form ref={formRef} action={formAction} className={`${form.form} ${styles.setupForm}`}>
            {state.error && <p className={form.error} role="alert">{state.error}</p>}
            <label className={form.field}>
                Organisasjonsnummer (valgfritt)
                <input name="orgNumber" inputMode="numeric" maxLength={11} defaultValue={value("orgNumber")}/>
            </label>
            <button type="button" className={`${styles.secondaryButton} ${styles.registryButton}`} onClick={fillFromRegistry} disabled={looking}>
                {looking ? "Henter…" : "Hent fra Brønnøysund"}
            </button>
            {registry && <p className={registry.ok ? form.hint : form.error} role="status">{registry.message}</p>}
            <label className={form.field}>
                Bedriftsnavn
                <input name="businessName" required maxLength={200} defaultValue={value("businessName")}/>
            </label>
            <label className={form.field}>
                Kategori
                <GlassSelect key={value("category")} name="category" required placeholder="Velg kategori"
                             defaultValue={value("category")} groups={categoryOptionGroups}/>
            </label>
            <label className={form.field}>
                Adresse
                <input name="address" required maxLength={200} defaultValue={value("address")}/>
            </label>
            <div className={form.pair}>
                <label className={form.field}>
                    Postnummer
                    <input name="postalCode" required inputMode="numeric" pattern="[0-9]{4}" maxLength={4}
                           defaultValue={value("postalCode")}/>
                </label>
                <label className={form.field}>
                    By
                    <input name="city" required maxLength={200} defaultValue={value("city")}/>
                </label>
            </div>
            <label className={form.field}>
                Telefon (valgfritt, eieren fyller inn når de tar over)
                <input name="phone" type="tel" maxLength={20} defaultValue={value("phone")}/>
            </label>
            <label className={form.field}>
                E-post til kunder (valgfritt)
                <input name="contactEmail" type="email" maxLength={250} defaultValue={value("contactEmail")}/>
            </label>
            <label className={form.field}>
                Prisliste
                <textarea name="priceList" required rows={8} maxLength={10000} placeholder={example}
                          defaultValue={value("priceList")} className={styles.textarea}/>
            </label>
            <p className={form.hint}>
                Én tjeneste per linje: navn; minutter; pris. Lengden kan også skrives «1 t 30 min». Tom pris eller
                «etter avtale» betyr pris etter avtale, og «fra 450» blir 450 kr med en merknad om fra-pris.
                Rader kopiert fra et regneark virker også.
            </p>
            <label className={form.field}>
                Hvordan fant de BESTI? (valgfritt)
                <GlassSelect key={value("referralSource")} name="referralSource" defaultValue={value("referralSource")}
                             options={[{ value: "", label: "Velg" }, ...referralSources.map((source) => ({ value: source, label: source }))]}/>
            </label>
            <label className={form.field}>
                Anbefalt av en annen bedrift? Kode (valgfritt)
                <input name="referralCode" maxLength={12} placeholder="F.eks. K7M2QX" defaultValue={value("referralCode")}
                       autoCapitalize="characters"/>
            </label>
            <p className={form.hint}>Står i e-posten («Anbefalt av kode») når de kom via en kollegas lenke.</p>
            <SubmitButton className={form.primaryButton} pendingText="Setter opp…">Sett opp bedriften</SubmitButton>
        </form>
    );
}
