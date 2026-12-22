import type { Metadata } from "next";
import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import TrackOnce from "@/components/TrackOnce/TrackOnce";
import { DEMO_PAGES } from "@/lib/demoPages";
import { privatePage } from "@/lib/site";
import styles from "@/app/registrer-bedrift/page.module.css";

export const metadata: Metadata = { title: "Takk!", robots: privatePage };

type ThanksProps = {
    searchParams: Promise<{ fra?: string; plass?: string }>;
};

// After "Send meg et forslag". Umami counts the request here, so only requests that really went through are counted
export default async function ProposalThanksPage({ searchParams }: ThanksProps) {
    const { fra, plass } = await searchParams;
    const fromRegister = fra === "registrer-bedrift";
    return (
        <main className={styles.main}>
            {fromRegister
                ? <TrackOnce event="reg-forslag-send"/>
                : <TrackOnce event="fb-forslag-send" data={{ plass: plass ?? "midt" }}/>}
            <h1 className={styles.title}>Takk!</h1>
            <p className={styles.glad}><CrystalIcon name="stjerne"/>Vi sender dere lenken innen 24 timer (hverdager).</p>
            <p className={styles.demo}>
                Vi lager siden med bildene, tjenestene og prisene deres. Dere ser den før noen kunder gjør det,
                og bestemmer selv om dere vil bruke den. Gratis, uten binding.
            </p>
            <p className={styles.demo}>
                Imens kan dere se en eksempelside:{" "}
                {DEMO_PAGES.map((demo, i) => (
                    <span key={demo.slug}>{i > 0 && ", "}<NextLink href={`/${demo.slug}`}>{demo.label}</NextLink></span>
                ))}.
            </p>
            <NextLink href="/" className={styles.primaryButton}>Til forsiden</NextLink>
        </main>
    );
}
