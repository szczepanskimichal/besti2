import type { Metadata } from "next";
import Link from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import FeedbackForm from "./FeedbackForm";
import panel from "../page.module.css";
import styles from "./page.module.css";

export const metadata: Metadata = { title: "Gi oss tilbakemelding" };

type Props = { searchParams: Promise<{ fra?: string; takk?: string }> };

// "Gi oss tilbakemelding": straight to BESTI, read by a person (fra = the panel page the owner came from)
export default async function FeedbackPage({ searchParams }: Props) {
    const { fra, takk } = await searchParams;
    const page = fra && /^\/panel[a-z0-9/\-]*$/.test(fra) ? fra : "";
    return (
        <main className={`${panel.main} ${styles.main}`}>
            <Link href={page || "/panel"} className={styles.back}>← Tilbake</Link>
            <h1 className={panel.title}>Gi oss tilbakemelding</h1>
            {takk ? (
                <section className={styles.thanks} role="status">
                    <CrystalIcon name="hjerte"/>
                    <div>
                        <p className={styles.thanksTitle}>Takk! Vi har fått meldingen din.</p>
                        <p>Vi leser alt selv og svarer på e-post hvis vi lurer på noe.</p>
                        <Link href="/panel">Til kalenderen</Link>
                    </div>
                </section>
            ) : (
                <>
                    <p className={styles.lead}>
                        Mangler det noe, eller er det noe som ikke virker? Skriv det her, så kommer det rett til oss.
                        Et skjermbilde hjelper oss å forstå.
                    </p>
                    <FeedbackForm page={page}/>
                </>
            )}
        </main>
    );
}
