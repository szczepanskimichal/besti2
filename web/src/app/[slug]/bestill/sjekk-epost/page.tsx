import styles from "../../../logg-inn/page.module.css";

// After "Bestill timen" without an account: one thing left, the click in the e-mail
export default function CheckEmailPage() {
    return (
        <main className={styles.main}>
            <h1 className={styles.title}>Sjekk e-posten din</h1>
            <p className={styles.muted}>
                Vi har sendt deg en lenke. Klikk på den, så er timen bestilt og kontoen din klar. Du trenger ikke
                velge tiden på nytt.
            </p>
            <p className={styles.muted}>
                Fikk du ingen e-post? Sjekk søppelpost. Lenken virker i 48 timer.
            </p>
        </main>
    );
}
