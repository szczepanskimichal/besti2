import ShareButton from "@/components/ShareButton/ShareButton";
import CopyButton from "@/components/CopyButton/CopyButton";
import { SITE_URL } from "@/lib/site";
import styles from "./TipsShare.module.css";

type TipsShareProps = {
    businessSlug: string;
    businessName: string;
    code: string;
    friendStamps: number; // extra stamps already earned from friends
};

// "Tips en venn" under a stamp card: the customer's own link to the business. When a friend books the first
// visit through it, both get one stamp after that visit
export default function TipsShare({ businessSlug, businessName, code, friendStamps }: TipsShareProps) {
    const path = `/${businessSlug}?tips=${code}`;
    const text = `Jeg pleier å bestille hos ${businessName} på BESTI. Bestill via lenken min, så får vi begge et stempel på stempelkortet!`;
    return (
        <div className={styles.tips}>
            <p className={styles.title}>Tips en venn</p>
            <p className={styles.text}>
                Når en venn bestiller sin første time via lenken din, får dere begge et stempel etter besøket.
            </p>
            <div className={styles.actions}>
                <ShareButton path={path} title={businessName} text={text} label="Del lenken" className={styles.button}/>
                <CopyButton text={`${SITE_URL}${path}`} label="Kopier lenken" className={styles.button}/>
            </div>
            {friendStamps > 0 && (
                <p className={styles.earned}>
                    {friendStamps === 1 ? "1 stempel" : `${friendStamps} stempler`} fra venner så langt
                </p>
            )}
        </div>
    );
}
