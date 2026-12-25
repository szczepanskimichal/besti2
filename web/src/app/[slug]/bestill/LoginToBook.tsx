import NextLink from "next/link";
import GoogleButton from "@/components/GoogleButton/GoogleButton";
import styles from "./page.module.css";

// Not logged in after picking a time: one clear next step instead of two small links.
// Both ways come back to the same time (neste), also after confirming the e-mail.
export default function LoginToBook({ next }: { next: string }) {
    const back = encodeURIComponent(next);
    return (
        <div className={styles.loginToBook}>
            <p className={styles.loginToBookTitle}>Siste steg: lag en gratis konto</p>
            <p className={styles.muted}>
                Det tar under ett minutt. Da får du bekreftelse og påminnelse, og kan avbestille selv.
                Timen du valgte venter på deg.
            </p>
            <div className={styles.loginToBookButtons}>
                <NextLink href={`/registrer?neste=${back}`} className={styles.loginToBookPrimary}
                          data-umami-event="bestill-opprett-konto">
                    Opprett konto og bestill
                </NextLink>
                <GoogleButton next={next} signup event="bestill-google"/>
                <NextLink href={`/logg-inn?neste=${back}`} className={styles.loginToBookSecondary}
                          data-umami-event="bestill-logg-inn">
                    Har du konto? Logg inn
                </NextLink>
            </div>
        </div>
    );
}
