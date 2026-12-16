import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import styles from "./DemoBanner.module.css";

// On BESTI's example page (and its booking page): says it is an example and leads the business to sign up
export default function DemoBanner() {
    return (
        <aside className={styles.banner} aria-label="Eksempelside">
            <p className={styles.title}><CrystalIcon name="stjerne"/>Eksempelside</p>
            <p className={styles.text}>
                Slik kan siden til bedriften din se ut på BESTI: bilder, tjenester, priser, ansatte og ledige tider.
                Kundene bestiller selv, døgnet rundt. Her kan du ikke bestille.
            </p>
            <NextLink href="/registrer-bedrift" className={styles.button}>Registrer bedriften gratis</NextLink>
            <p className={styles.credit}>Bildene er fra Unsplash.</p>
        </aside>
    );
}

// A bar at the bottom of the example page, so the sign-up button is always one tap away
export function DemoBar() {
    return (
        <>
            {/* Room for the bar, so it never covers the end of the page */}
            <div className={styles.barSpace} aria-hidden="true"/>
            <div className={styles.bar}>
                <span className={styles.barText}>Vil du ha en slik side?</span>
                <NextLink href="/registrer-bedrift" className={`${styles.button} ${styles.barButton}`}>
                    Registrer gratis
                </NextLink>
            </div>
        </>
    );
}
