"use client";
import { useActionState, useState } from "react";
import type { FormState } from "@/lib/formState";
import type { Service } from "@/lib/types";
import { formatPrice } from "@/lib/format";
import { pageThemeLabel, pageThemes } from "@/lib/pageThemes";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { setPageThemeAction } from "./actions";
import page from "../../[slug]/page.module.css";
import styles from "./profil.module.css";

type Props = { current: string; slug: string; description: string | null; services: Service[] };

// "Velg bakgrunn for siden" (Ada's design 29.12): 3x3 tiles, a preview of the firm's own «Tjenester» and Lagre
export default function ThemeForm({ current, slug, description, services }: Props) {
    const [state, formAction] = useActionState<FormState, FormData>(setPageThemeAction, {});
    const [chosen, setChosen] = useState(current);
    const theme = pageThemes.find((t) => t.value === chosen) ?? pageThemes[0];
    const classic = theme.css === "classic";
    const sample = services.slice(0, 2);

    return (
        <form action={formAction} className={styles.section} id="bakgrunn">
            <h2 className={styles.sectionTitle}>Velg bakgrunn for siden <span className={styles.newBadge}>Nyhet</span></h2>
            <p className={styles.question}>
                Velg bakgrunnen bak «Tjenester» på siden din. Toppen, menyen og BESTI-merkene beholder BESTI-fargene.
            </p>
            {state.error && <p className={styles.error} role="alert">{state.error}</p>}
            <div className={styles.themeGrid} role="radiogroup" aria-label="Bakgrunn">
                {pageThemes.map((t) => (
                    <label key={t.css} className={styles.themeTile}
                           style={{ backgroundImage: `url("${t.wallpaper}")`, ["--ring" as string]: t.ring }}>
                        <input type="radio" name="theme" value={t.value} checked={chosen === t.value}
                               onChange={() => setChosen(t.value)}/>
                        {t.value === "" && <span className={styles.themeStandard}>Standard</span>}
                        <span className={styles.themeCheck} aria-hidden="true">✓</span>
                        <span className={t.css === "classic" || t.css === "salvie" ? `${styles.themeName} ${styles.themeNameLight}` : styles.themeName}>
                            <small>BESTI</small>{t.label}
                        </span>
                    </label>
                ))}
            </div>

            <div className={styles.previewHead}>
                <h3 className={styles.previewTitle}>Forhåndsvisning</h3>
                <span className={styles.previewName}>{pageThemeLabel(chosen)}</span>
            </div>
            <div className={styles.preview} data-theme={theme.css}>
                <section className={classic ? page.classicCards : page.zone}>
                    <h2 className={page.sectionTitle}>Tjenester</h2>
                    {description && <p className={page.description}>{description}</p>}
                    <ul className={page.list}>
                        {sample.map((s) => (
                            <li key={s.id} className={page.service}>
                                <h3 className={page.serviceName}>{s.name}</h3>
                                {s.description && <p className={page.muted}>{s.description}</p>}
                                <div className={page.serviceMeta}>
                                    <span className={page.price}>{formatPrice(s.priceNok, s.priceType)}</span>
                                    <span className={page.duration}>{s.durationMinutes} min</span>
                                    <span className={page.bookButton}>Bestill</span>
                                </div>
                            </li>
                        ))}
                    </ul>
                </section>
            </div>
            <p className={styles.fieldHint}>Kundene ser den nye bakgrunnen med en gang du lagrer. Du kan bytte når du vil.</p>
            <div className={styles.buttons}>
                <a href={`/${slug}`} target="_blank" rel="noreferrer" className={styles.secondaryButton}>Se siden min</a>
                <SubmitButton className={styles.saveButton} pendingText="Lagrer…">Lagre bakgrunn</SubmitButton>
            </div>
        </form>
    );
}
