import type { Metadata } from "next";
import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import GoogleButton from "@/components/GoogleButton/GoogleButton";
import { getReferrer } from "@/lib/api";
import RegisterBusinessForm from "./RegisterBusinessForm";
import HelpBox from "./HelpBox";
import ProposalForm from "@/components/ProposalForm/ProposalForm";
import { registerAction } from "./actions";
import { DEMO_PAGES } from "@/lib/demoPages";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Registrer bedriften din",
    alternates: { canonical: "/registrer-bedrift" },
    description: "Få kundene dine til å bestille time på nett. Gratis, tar 2 minutter.",
};

type RegisterBusinessProps = {
    searchParams: Promise<{ verv?: string }>;
};

export default async function RegisterBusinessPage({ searchParams }: RegisterBusinessProps) {
    // "Anbefal BESTI": ?verv=CODE from a colleague's link; only a code that belongs to an open business is kept
    const { verv } = await searchParams;
    const referrer = verv ? await getReferrer(verv) : null;
    const referralCode = referrer ? verv!.trim().toUpperCase() : undefined;
    // The colleague's code survives the trip to Google and back
    const afterGoogle = `/registrer-bedrift/fullfor${referralCode ? `?verv=${encodeURIComponent(referralCode)}` : ""}`;
    return (
        <main className={styles.main}>
            <h1 className={styles.title}>Registrer bedriften din</h1>
            <p className={styles.lead}>Gratis, og det tar 2 minutter.</p>
            <p className={styles.glad}>Har du ikke organisasjonsnummer ennå? Ikke noe problem.</p>
            {/* "Få et forslag gratis": for those who would rather not fill in anything; at the top, closed until opened */}
            <details className={styles.proposal}>
                <summary data-umami-event="reg-forslag-open">Ikke tid? Send navnet, så lager vi siden for deg</summary>
                <ProposalForm source="registrer-bedrift" id="forslag"/>
            </details>
            <p className={styles.glad}>
                <CrystalIcon name="stjerne"/>
                {referrer ? `${referrer} anbefalte BESTI. Vi gleder oss til å ha dere med!` : "Vi gleder oss til å ha deg med i BESTI!"}
            </p>
            {/* BESTI's example pages (one per kind of business): see how a business page looks before signing up */}
            <p className={styles.demo}>
                Vil du se hvordan det ser ut først? Se en eksempelside:{" "}
                {DEMO_PAGES.map((demo, i) => (
                    <span key={demo.slug}>{i > 0 && ", "}<NextLink href={`/${demo.slug}`} data-umami-event="reg-demo"
                                                                   data-umami-event-bransje={demo.label}>{demo.label}</NextLink></span>
                ))}
                {" "}eller <NextLink href="/for-bedrifter">les hva dere får</NextLink>.
            </p>
            <GoogleButton next={afterGoogle} business event="reg-google"/>
            <RegisterBusinessForm action={registerAction} withLogin method="epost" referralCode={referralCode}/>
            <HelpBox/>
        </main>
    );
}
