"use client";
import { useActionState, useRef, useState, type ChangeEvent } from "react";
import NextLink from "next/link";
import { categoryOptionGroups } from "@/lib/categories";
import { referralSources } from "@/lib/referralSources";
import type { FormState } from "@/lib/formState";
import { track } from "@/lib/track";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import styles from "./page.module.css";
import GlassSelect from "@/components/GlassSelect/GlassSelect";

type Found = { name: string; address: string; postalCode: string; city: string };

// The short business sign-up: the org number fills in name and address from Brønnøysund by itself, so the owner
// only types org number, category, phone and (with e-mail) the login. Everything else waits for the panel.
// withLogin = false after "Fortsett med Google" (the account already exists). On an error every field stays
// filled in, only the password is typed again. referralCode = "Anbefal BESTI": sent along unseen
export default function RegisterBusinessForm({ action, withLogin, referralCode, method }: {
    action: (previous: FormState, formData: FormData) => Promise<FormState>;
    withLogin: boolean;
    referralCode?: string;
    method: "epost" | "google";
}) {
    const [state, formAction] = useActionState<FormState, FormData>(async (previous, formData) => {
        track("reg-send", { metode: method });
        const result = await action(previous, formData);
        if (result.error) track("reg-feil", { metode: method, feil: result.error.slice(0, 80) });
        return result;
    }, {});
    const value = (field: string) => state.values?.[field] ?? "";
    const started = useRef(false);
    const [orgNumber, setOrgNumber] = useState(value("orgNumber"));
    const [name, setName] = useState(value("businessName"));
    const [address, setAddress] = useState({ address: value("address"), postalCode: value("postalCode"), city: value("city") });
    // "found": name and address came from Brønnøysund; "manual": the owner types them (not found, or "Endre")
    const [registry, setRegistry] = useState<"idle" | "looking" | "found" | "manual">(value("address") ? "manual" : "idle");
    const [registryMessage, setRegistryMessage] = useState<string | null>(null);
    // "Ingen organisasjonsnummer? Ikke noe problem": many work from home without a registered business
    const [noOrgNumber, setNoOrgNumber] = useState(Boolean(value("address")) && !value("orgNumber"));

    // An error from the server: show the typed values again (adjusted while drawing, React's pattern for this)
    const [shownValues, setShownValues] = useState(state.values);
    if (state.values && state.values !== shownValues) {
        setShownValues(state.values);
        setOrgNumber(state.values.orgNumber ?? "");
        setName(state.values.businessName ?? "");
        setAddress({ address: state.values.address ?? "", postalCode: state.values.postalCode ?? "", city: state.values.city ?? "" });
        if (state.values.address) setRegistry("manual");
        setNoOrgNumber(Boolean(state.values.address) && !state.values.orgNumber);
    }

    function withoutOrgNumber() {
        setNoOrgNumber(true);
        setOrgNumber("");
        setRegistryMessage(null);
        setRegistry("manual");
        track("reg-uten-orgnr");
    }

    function start() {
        if (started.current) return;
        started.current = true;
        track("reg-start", { metode: method });
    }

    // Nine digits typed: ask Brønnøysund at once and fill in what it knows (everything can still be changed)
    async function changeOrgNumber(event: ChangeEvent<HTMLInputElement>) {
        const digits = event.target.value.replace(/\D/g, "").slice(0, 9);
        setOrgNumber(digits);
        if (digits.length !== 9) {
            if (registry === "found") setRegistry("idle");
            setRegistryMessage(null);
            return;
        }
        setRegistry("looking");
        try {
            const res = await fetch(`/registrer-bedrift/brreg?orgnr=${digits}`, { cache: "no-store" });
            const body = await res.json();
            if (!res.ok) {
                setRegistry("manual");
                setRegistryMessage(body.message ?? "Fant ikke bedriften. Skriv inn navn og adresse selv.");
                track("reg-orgnr", { svar: "ikke-funnet" });
                return;
            }
            const found: Found = body;
            setName((current) => current || found.name || "");
            setAddress({ address: found.address ?? "", postalCode: found.postalCode ?? "", city: found.city ?? "" });
            const complete = Boolean(found.address && found.postalCode && found.city);
            setRegistry(complete ? "found" : "manual");
            setRegistryMessage(complete ? null : "Fant bedriften, men ikke hele adressen. Fyll ut det som mangler.");
            track("reg-orgnr", { svar: "funnet" });
        } catch {
            setRegistry("manual");
            setRegistryMessage("Brønnøysundregistrene svarer ikke akkurat nå. Skriv inn navn og adresse selv.");
            track("reg-orgnr", { svar: "feil" });
        }
    }

    // Name and address are always visible until Brønnøysund has filled them in, so nothing required is hidden
    // (before, without an org number they stayed hidden until «Registrer uten» and the form could not be sent)
    const showFields = registry === "manual" || registry === "idle";

    return (
        <form action={formAction} className={styles.form} onFocus={start}>
            {referralCode && <input type="hidden" name="referralCode" value={referralCode}/>}
            {state.error && <p className={styles.error} role="alert">{state.error}</p>}

            {noOrgNumber ? (
                <div className={styles.found} role="status">
                    <CrystalIcon name="stjerne"/>
                    <span>
                        <strong>Uten organisasjonsnummer</strong>
                        <span>Helt i orden. Vi ser over siden før kundene ser den. Merket «Verifisert bedrift» får bare
                            bedrifter med organisasjonsnummer.</span>
                    </span>
                    <input type="hidden" name="orgNumber" value=""/>
                    <button type="button" className={styles.foundEdit} onClick={() => setNoOrgNumber(false)}>Har nummer</button>
                </div>
            ) : (
                <>
                    <label className={styles.field}>
                        <span>Organisasjonsnummer <span className={styles.optional}>(valgfritt)</span></span>
                        <input name="orgNumber" inputMode="numeric" pattern="[0-9]{9}" maxLength={11}
                               autoComplete="off" placeholder="9 siffer" value={orgNumber} onChange={changeOrgNumber}/>
                    </label>
                    {registry !== "found" && (
                        <p className={styles.noOrg}>
                            Ingen organisasjonsnummer ennå? Ikke noe problem.{" "}
                            <button type="button" className={styles.foundEdit} onClick={withoutOrgNumber}>Registrer uten</button>
                        </p>
                    )}
                </>
            )}
            {registry === "looking" && <p className={styles.hint} role="status">Henter fra Brønnøysund…</p>}
            {registryMessage && <p className={styles.hint} role="status">{registryMessage}</p>}

            {registry === "found" && (
                <div className={styles.found} role="status">
                    <CrystalIcon name="stjerne"/>
                    <span>
                        <strong>Funnet i Brønnøysund</strong>
                        <span>{address.address}, {address.postalCode} {address.city}</span>
                    </span>
                    <button type="button" className={styles.foundEdit} onClick={() => setRegistry("manual")}>Endre</button>
                </div>
            )}

            {(registry === "found" || showFields) && (
                <label className={styles.field}>
                    Navn på siden
                    <input name="businessName" required maxLength={200} autoComplete="organization"
                           value={name} onChange={(e) => setName(e.target.value)}/>
                </label>
            )}
            {registry === "found" && name === name.toUpperCase() && name.length > 3 && (
                <p className={styles.hint}>Tips: skriv navnet slik kundene kjenner dere, f.eks. «Glow Studio».</p>
            )}

            {showFields ? (
                <>
                    <label className={styles.field}>
                        Adresse
                        <input name="address" required maxLength={200} autoComplete="street-address" value={address.address}
                               onChange={(e) => setAddress({ ...address, address: e.target.value })}/>
                    </label>
                    <div className={styles.pair}>
                        <label className={styles.field}>
                            Postnummer
                            <input name="postalCode" required inputMode="numeric" pattern="[0-9]{4}" maxLength={4}
                                   autoComplete="postal-code" value={address.postalCode}
                                   onChange={(e) => setAddress({ ...address, postalCode: e.target.value })}/>
                        </label>
                        <label className={styles.field}>
                            By
                            <input name="city" required autoComplete="address-level2" value={address.city}
                                   onChange={(e) => setAddress({ ...address, city: e.target.value })}/>
                        </label>
                    </div>
                </>
            ) : (
                <>
                    <input type="hidden" name="address" value={address.address}/>
                    <input type="hidden" name="postalCode" value={address.postalCode}/>
                    <input type="hidden" name="city" value={address.city}/>
                </>
            )}

            <label className={styles.field}>
                Kategori
                {/* key: the list only takes a new defaultValue when it is created again */}
                <GlassSelect key={value("category")} name="category" required placeholder="Velg kategori"
                             defaultValue={value("category")} groups={categoryOptionGroups}/>
            </label>
            <label className={styles.field}>
                Telefon
                <input name="phone" type="tel" required maxLength={20} autoComplete="tel" defaultValue={value("phone")}/>
            </label>

            {withLogin && (
                <>
                    <label className={styles.field}>
                        E-post for innlogging
                        <input name="email" type="email" required maxLength={250} autoComplete="email"
                               defaultValue={value("email")}/>
                    </label>
                    <label className={styles.field}>
                        Passord
                        <input name="password" type="password" required minLength={6} autoComplete="new-password"/>
                    </label>
                    <p className={styles.hint}>Minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.</p>
                </>
            )}

            {/* Nice to have, never needed to start: closed so the form stays short */}
            <details className={styles.more} open={Boolean(value("contactEmail") || value("referralSource") || value("referralCode"))}>
                <summary>Flere valg (valgfritt)</summary>
                <label className={styles.field}>
                    E-post til kunder
                    <input name="contactEmail" type="email" maxLength={250} defaultValue={value("contactEmail")}/>
                </label>
                <p className={styles.hint}>Vises på siden. Bruk en annen adresse enn den du logger inn med.</p>
                <label className={styles.field}>
                    Hvor hørte du om BESTI?
                    <GlassSelect key={value("referralSource")} name="referralSource" defaultValue={value("referralSource")}
                                 options={[{ value: "", label: "Velg" }, ...referralSources.map((source) => ({ value: source, label: source }))]}/>
                </label>
                {!referralCode && (
                    <label className={styles.field}>
                        Anbefalt av en annen bedrift? Kode
                        <input name="referralCode" maxLength={12} autoComplete="off" autoCapitalize="characters"
                               defaultValue={value("referralCode")} placeholder="F.eks. VN3HC5"/>
                    </label>
                )}
            </details>

            <label className={styles.checkbox}>
                <input type="checkbox" name="businessUse" required defaultChecked={value("businessUse") === "on"}/>
                <span>
                    Jeg driver næringsvirksomhet og registrerer bedriften som næringsdrivende, ikke som privatperson.
                    Det gjelder også uten organisasjonsnummer.
                </span>
            </label>
            <label className={styles.checkbox}>
                <input type="checkbox" name="acceptDataProcessing" required
                       defaultChecked={value("acceptDataProcessing") === "on"}/>
                <span>
                    Jeg godtar <NextLink href="/vilkar">vilkårene</NextLink>, også{" "}
                    <NextLink href="/vilkar#databehandleravtale">databehandleravtalen</NextLink>, og bekrefter at
                    jeg har lest <NextLink href="/personvern">personvernerklæringen</NextLink>, og at bedriften ikke
                    tilbyr <NextLink href="/vilkar#forbudte-tjenester">forbudte tjenester</NextLink> (for eksempel
                    seksuelle tjenester, narkotika eller vold).
                </span>
            </label>
            <SubmitButton className={styles.primaryButton} pendingText="Registrerer…" disabled={registry === "looking"}>
                <CrystalIcon name="stjerne"/>Registrer bedrift
            </SubmitButton>
            <p className={styles.hint}>
                Tjenester, priser, åpningstider og bilder legger du inn etterpå i panelet, eller vi gjør det for deg.
            </p>
        </form>
    );
}
