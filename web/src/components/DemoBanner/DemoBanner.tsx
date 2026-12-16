import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import styles from "./DemoBanner.module.css";

// On BESTI's example page (and its booking page): says it is an example and leads the business to sign up
export default function DemoBanner() {
    return (
        <aside className={styles.banner} aria-label="Eksempelside">
            <p className={styles.title}><CrystalIcon name="stjerne"/>Eksempelside</p>
            <p className={styles.text}>
                Slik kan siden til bedriften din se ut på BESTI. Se tjenestene, de ansatte og de ledige tidene.
                Her kan du ikke bestille.
            </p>
            <NextLink href="/registrer-bedrift" className={styles.button}>Registrer bedriften gratis</NextLink>
        </aside>
    );
}
