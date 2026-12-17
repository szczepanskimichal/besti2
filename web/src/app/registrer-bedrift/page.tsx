import type { Metadata } from "next";
import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import { getReferrer } from "@/lib/api";
import RegisterBusinessForm from "./RegisterBusinessForm";
import { DEMO_PAGES } from "@/lib/demoPages";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Registrer bedriften din",
    alternates: { canonical: "/registrer-bedrift" },
    description: "Få kundene dine til å bestille time på nett.",
};

type RegisterBusinessProps = {
    searchParams: Promise<{ verv?: string }>;
};

export default async function RegisterBusinessPage({ searchParams }: RegisterBusinessProps) {
    // "Anbefal BESTI": ?verv=CODE from a colleague's link; only a code that belongs to an open business is kept
    const { verv } = await searchParams;
    const referrer = verv ? await getReferrer(verv) : null;
    return (
        <main className={styles.main}>
            <h1 className={styles.title}>Registrer bedriften din</h1>
            <p className={styles.lead}>Få kundene dine til å bestille time på nett.</p>
            <p className={styles.glad}>
                <CrystalIcon name="stjerne"/>
                {referrer ? `${referrer} anbefalte BESTI. Vi gleder oss til å ha dere med!` : "Vi gleder oss til å ha deg med i BESTI!"}
            </p>
            {/* BESTI's example pages (one per kind of business): see how a business page looks before signing up */}
            <p className={styles.demo}>
                Vil du se hvordan det ser ut først? Se en eksempelside:{" "}
                {DEMO_PAGES.map((demo, i) => (
                    <span key={demo.slug}>{i > 0 && ", "}<NextLink href={`/${demo.slug}`}>{demo.label}</NextLink></span>
                ))}
                {" "}eller <NextLink href="/for-bedrifter">les hva dere får</NextLink>.
            </p>
            <RegisterBusinessForm referralCode={referrer ? verv!.trim().toUpperCase() : undefined}/>
        </main>
    );
}