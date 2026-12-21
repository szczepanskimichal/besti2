import type { Metadata } from "next";
import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import TrackOnce from "@/components/TrackOnce/TrackOnce";
import { privatePage } from "@/lib/site";
import HelpBox from "../HelpBox";
import styles from "../page.module.css";

export const metadata: Metadata = { title: "Bedriften er registrert", robots: privatePage };

// After a sign-up with Google: no e-mail to confirm, the business waits only for BESTI's check.
// A public page on purpose: Umami counts "reg-ferdig" here (it never counts inside the panel)
export default function BusinessRegisteredPage() {
    return (
        <main className={styles.main}>
            <TrackOnce event="reg-ferdig" data={{ metode: "google" }}/>
            <h1 className={styles.title}>Bedriften er registrert!</h1>
            <p className={styles.glad}><CrystalIcon name="stjerne"/>Velkommen til BESTI</p>
            <p className={styles.demo}>
                Før kundene ser siden, sjekker vi bedriften, vanligvis innen én arbeidsdag. Du får beskjed på e-post.
                Imens kan du legge inn tjenester, priser, åpningstider og bilder i panelet.
            </p>
            <NextLink href="/panel" className={styles.primaryButton}>Gå til panelet</NextLink>
            <HelpBox/>
        </main>
    );
}
