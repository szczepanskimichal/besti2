import Link from "next/link";
import { GOOGLE_LOGIN_ENABLED } from "@/lib/site";
import styles from "./GoogleButton.module.css";

// "Fortsett med Google" on Logg inn and Opprett konto; nothing at all while Google login is not set up.
// A plain link: the route sends the visitor on to Google. business = on Registrer bedrift (the business is filled in
// after Google). event = the Umami name for the click (counted without cookies, see Analytics)
export default function GoogleButton({ next, signup = false, business = false, event }: {
    next?: string; signup?: boolean; business?: boolean; event?: string;
}) {
    if (!GOOGLE_LOGIN_ENABLED) {
        return null;
    }

    const href = next ? `/logg-inn/google?neste=${encodeURIComponent(next)}` : "/logg-inn/google";
    return (
        <>
            <a href={href} className={styles.button} data-umami-event={event}>
                <svg className={styles.logo} viewBox="0 0 48 48" aria-hidden="true">
                    <path fill="#EA4335" d="M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z"/>
                    <path fill="#4285F4" d="M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z"/>
                    <path fill="#FBBC05" d="M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z"/>
                    <path fill="#34A853" d="M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z"/>
                </svg>
                Fortsett med Google
            </a>
            <p className={styles.terms}>
                {business
                    ? "Raskest: logg inn med Google, så fyller du bare inn bedriften etterpå. Du godtar"
                    : signup
                        ? "Med Google lager vi en kundekonto med navnet og e-posten din, og du godtar"
                        : "Logger du inn med Google første gang, lager vi en kundekonto og du godtar"}{" "}
                <Link href="/vilkar">vilkårene</Link> og <Link href="/personvern">personvernet</Link>.
            </p>
            <p className={styles.divider}>eller med e-post</p>
        </>
    );
}
