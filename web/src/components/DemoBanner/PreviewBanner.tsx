import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import styles from "./DemoBanner.module.css";

const INSTAGRAM = "https://www.instagram.com/bestiapp.no/";

function activateMail(name: string) {
    return `mailto:post@bestiapp.no?${new URLSearchParams({
        subject: `Aktiver siden: ${name}`,
        body: `Hei!\n\nVi vil gjerne ta i bruk siden til ${name} på BESTI.\n\nE-post for innlogging:\nTelefon:\nEndringer (tjenester, priser, åpningstider):\n`,
    }).toString().replace(/\+/g, "%20")}`;
}

// "Forslag til {Firma} fra BESTI": on a page BESTI set up, opened with the secret preview link before anyone owns it.
// Same lilac frame as the example pages (lilac = not live yet); nobody can book here
export default function PreviewBanner({ name }: { name: string }) {
    return (
        <aside className={styles.banner} id="forslag" aria-label="Forslag fra BESTI">
            <p className={styles.title}><CrystalIcon name="stjerne"/>Forslag til {name} fra BESTI</p>
            <p className={styles.text}>
                Vi har laget denne siden for dere, med tjenestene og prisene deres. Den er ikke synlig for kunder ennå,
                og ingen kan bestille her. Vil dere ta den i bruk? Svar oss, så får dere en lenke der dere velger passord.
                Alt kan endres etterpå. Gratis i oppstartsperioden, ingen binding.
            </p>
            <a href={activateMail(name)} className={styles.button} data-umami-event="forslag-aktiver">Aktiver siden</a>
            <p className={styles.credit}>
                Eller svar oss på <a href={INSTAGRAM} target="_blank" rel="noopener noreferrer"
                                     data-umami-event="forslag-instagram">Instagram</a>.
            </p>
        </aside>
    );
}

// A bar at the bottom, so "Aktiver siden" is always one tap away
export function PreviewBar({ name }: { name: string }) {
    return (
        <>
            <div className={styles.barSpace} aria-hidden="true"/>
            <div className={styles.bar}>
                <div className={styles.barMain}>
                    <span className={styles.barText}>Liker dere siden?</span>
                    <a href={activateMail(name)} className={`${styles.button} ${styles.barButton}`}
                       data-umami-event="forslag-aktiver" data-umami-event-plass="bunn">Aktiver siden</a>
                </div>
            </div>
        </>
    );
}
