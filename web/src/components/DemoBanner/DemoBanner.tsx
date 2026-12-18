import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import styles from "./DemoBanner.module.css";

export const DEMO_SIGNUP_TEXT = "Få deres egen side gratis";

// Where the sign-up buttons on an example page lead: ?kilde= tells in the statistics which example page it came from
export function demoSignupHref(slug: string) {
    return `/registrer-bedrift?kilde=demo-${encodeURIComponent(slug)}`;
}

// On BESTI's example page (and its booking page): says it is an example and leads the business to sign up
export default function DemoBanner({ slug }: { slug: string }) {
    return (
        <aside className={styles.banner} aria-label="Eksempelside">
            <p className={styles.title}><CrystalIcon name="stjerne"/>Eksempelside</p>
            <p className={styles.text}>
                Slik kan siden til bedriften din se ut på BESTI: bilder, tjenester, priser, ansatte og ledige tider.
                Kundene bestiller selv, døgnet rundt. Her kan du ikke bestille.
            </p>
            <NextLink href={demoSignupHref(slug)} className={styles.button}>{DEMO_SIGNUP_TEXT}</NextLink>
            <p className={styles.credit}>Bildene er fra Unsplash.</p>
        </aside>
    );
}

// A bar at the bottom of the example page, so the sign-up button is always one tap away
export function DemoBar({ slug }: { slug: string }) {
    return (
        <>
            {/* Room for the bar, so it never covers the end of the page */}
            <div className={styles.barSpace} aria-hidden="true"/>
            <div className={styles.bar}>
                <div className={styles.barMain}>
                    <span className={styles.barText}>Vil dere ha en slik side?</span>
                    <NextLink href={demoSignupHref(slug)} className={`${styles.button} ${styles.barButton}`}>
                        {DEMO_SIGNUP_TEXT}
                    </NextLink>
                </div>
                <NextLink href="/for-bedrifter#vi-setter-opp" className={styles.barLink}>
                    Eller: vi setter opp alt for dere
                </NextLink>
            </div>
        </>
    );
}
