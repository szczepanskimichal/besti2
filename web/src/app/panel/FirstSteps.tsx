import Link from "next/link";
import type { BusinessDetails } from "@/lib/types";
import { hideFirstStepsAction } from "./actions";
import styles from "./FirstSteps.module.css";

// Sign-up gives Mon–Fri 09–17 and the business itself as the only employee
function hasDefaultHours(business: BusinessDetails) {
    return business.openingHours.length === 5
        && business.openingHours.every((h) => h.dayOfWeek >= 1 && h.dayOfWeek <= 5
            && h.opensAt.startsWith("09:00") && h.closesAt.startsWith("17:00"));
}

function hasOnlyDefaultEmployee(business: BusinessDetails) {
    return business.employees.length === 1
        && business.employees[0].name === business.name && !business.employees[0].lastName;
}

// "Kom i gang": what a new business should fill in before customers come, worked out from its own data.
// Gone when everything is done, or when the owner presses "Skjul"
export default function FirstSteps({ business, hoursChecked }: { business: BusinessDetails; hoursChecked: boolean }) {
    const steps = [
        {
            done: business.services.length > 0,
            href: "/panel/tjenester",
            title: "Legg til tjenester",
            text: "Velg fra forslagene for bransjen din, eller lag dine egne. Uten tjenester kan ingen bestille.",
        },
        {
            done: hoursChecked || !hasDefaultHours(business),
            href: "/panel/apningstider",
            title: "Sett åpningstidene",
            text: "Nå står det mandag–fredag 09–17. Kundene ser ledige tider hver halvtime innenfor åpningstidene, så endre dem hvis det ikke stemmer.",
        },
        {
            done: !hasOnlyDefaultEmployee(business),
            href: "/panel/ansatte",
            title: "Legg til ansatte",
            text: "Deg selv og de andre med navn, så kunden kan velge hvem.",
        },
        {
            done: business.logoUrl !== null && !!business.description,
            href: "/panel/profil",
            title: "Logo og beskrivelse",
            text: "Logoen vises i søket, beskrivelsen øverst på siden din.",
        },
        {
            done: business.gallery.length > 0,
            href: "/panel/galleri",
            title: "Bilder",
            text: "Noen bilder av lokalet eller arbeidet ditt gir mer tillit.",
        },
    ];
    const doneCount = steps.filter((s) => s.done).length;
    if (doneCount === steps.length) {
        return null;
    }

    return (
        <section className={styles.box} aria-labelledby="kom-i-gang">
            {/* Welcome for a new business; after the first steps it is just "Kom i gang" */}
            {/* Ada 2026-11-03: the crystal waving hand in the neon ring, like the empty lists */}
            <span className={styles.wave} aria-hidden="true">
                {/* eslint-disable-next-line @next/next/no-img-element -- small SVG icon, next/image not needed */}
                <img src="/ikoner/vinke.svg" alt="" className={styles.waveHand}/>
            </span>
            <div className={styles.head}>
                <h2 id="kom-i-gang" className={styles.title}>
                    {doneCount <= 1 ? `Velkommen til BESTI, ${business.name}!` : "Kom i gang"}
                </h2>
                <span className={styles.count}>{doneCount} av {steps.length} klare</span>
            </div>
            {doneCount <= 1 && (
                <p className={styles.intro}>
                    Fem korte steg, så er siden din klar for kunder. Det tar rundt 10 minutter.
                </p>
            )}
            <div className={styles.progress} role="progressbar" aria-label="Kom i gang" aria-valuemin={0}
                 aria-valuemax={steps.length} aria-valuenow={doneCount}>
                <span style={{ width: `${(doneCount / steps.length) * 100}%` }}/>
            </div>
            <ol className={styles.steps}>
                {steps.map((step) => (
                    <li key={step.href} className={step.done ? styles.done : undefined}>
                        <span className={styles.mark} aria-hidden="true">{step.done ? "✓" : ""}</span>
                        <div>
                            <Link href={step.href} className={styles.stepTitle}>
                                {step.title}
                                <span className={styles.srOnly}>{step.done ? " (ferdig)" : " (ikke ferdig)"}</span>
                            </Link>
                            {!step.done && <p className={styles.text}>{step.text}</p>}
                        </div>
                    </li>
                ))}
                <li>
                    <span className={styles.mark} aria-hidden="true">→</span>
                    <div>
                        <Link href="/panel/del" className={styles.stepTitle}>Del lenken og heng opp plakaten</Link>
                        <p className={styles.text}>Kundene dine finner deg via QR-koden, Instagram og Google.</p>
                    </div>
                </li>
            </ol>
            <form action={hideFirstStepsAction}>
                <button type="submit" className={styles.hide}>Skjul listen</button>
            </form>
        </section>
    );
}
