import type { AdminBusinessMedia } from "@/lib/types";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { adminDeleteImageAction, adminDescriptionAction } from "../../actions";
import AdminImageUpload from "./AdminImageUpload";
import styles from "../../admin.module.css";

type Props = {
    id: string;
    media: AdminBusinessMedia;
    // ?bilde=logo|gallery|slettet|tekst after a change
    saved?: string;
};

const SavedText: Record<string, string> = {
    logo: "Logoen er lagret.",
    gallery: "Bildet er lagt til.",
    slettet: "Bildet er slettet.",
    tekst: "Beskrivelsen er lagret.",
};

// "Bilder og beskrivelse" for a page nobody owns yet: BESTI adds the salon's logo, photos (e.g. from Instagram)
// and a short text, so the preview link looks like their own page. The owner changes them in the panel later
export default function AdminMediaCard({ id, media, saved }: Props) {
    return (
        <section className={styles.card} id="bilder">
            <h2 className={styles.cardTitle}>Bilder og beskrivelse</h2>
            <p className={styles.muted}>
                Det første bildet blir det store bildet øverst på siden. Bruk bare bilder bedriften selv har lagt ut
                (f.eks. på Instagram). Når eieren tar over, endrer de alt dette i panelet.
            </p>
            {saved && SavedText[saved] && <p className={styles.notice} role="status">{SavedText[saved]}</p>}

            <h3 className={styles.mediaHeading}>Logo</h3>
            <div className={styles.mediaRow}>
                {media.logoUrl
                    // eslint-disable-next-line @next/next/no-img-element
                    ? <img src={media.logoUrl} alt="Logo" className={styles.mediaLogo}/>
                    : <span className={styles.muted}>Ingen logo ennå.</span>}
            </div>
            <AdminImageUpload id={id} kind="logo" label={media.logoUrl ? "Bytt logo" : "Last opp logo"}/>

            <h3 className={styles.mediaHeading}>Forsidebilde og bilder ({media.gallery.length})</h3>
            {media.gallery.length > 0 ? (
                <ul className={styles.mediaGrid}>
                    {media.gallery.map((image, index) => (
                        <li key={image.id} className={styles.mediaItem}>
                            {/* eslint-disable-next-line @next/next/no-img-element */}
                            <img src={image.url} alt={index === 0 ? "Forsidebilde" : `Bilde ${index + 1}`}/>
                            {index === 0 && <span className={styles.mediaBadge}>Forsidebilde</span>}
                            <form action={adminDeleteImageAction}>
                                <input type="hidden" name="id" value={id}/>
                                <input type="hidden" name="imageId" value={image.id}/>
                                <SubmitButton className={styles.dangerButton} pendingText="Sletter …">Slett</SubmitButton>
                            </form>
                        </li>
                    ))}
                </ul>
            ) : <p className={styles.muted}>Ingen bilder ennå.</p>}
            <AdminImageUpload id={id} kind="gallery" label="Last opp bilde"/>

            <h3 className={styles.mediaHeading}>Beskrivelse</h3>
            <form action={adminDescriptionAction}>
                <input type="hidden" name="id" value={id}/>
                <label className={styles.srOnly} htmlFor="admin-beskrivelse">Beskrivelse</label>
                <textarea id="admin-beskrivelse" name="description" defaultValue={media.description ?? ""} maxLength={1000}
                          rows={4} placeholder="F.eks. «Frisør og negler på Hov. Vi elsker farge og lange negler.»"
                          className={styles.textarea}/>
                <SubmitButton className={styles.primaryButton} pendingText="Lagrer …">Lagre beskrivelse</SubmitButton>
            </form>
        </section>
    );
}
