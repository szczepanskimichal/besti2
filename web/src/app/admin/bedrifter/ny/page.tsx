import type { Metadata } from "next";
import Link from "next/link";
import SetupForm from "./SetupForm";
import styles from "../../admin.module.css";

export const metadata: Metadata = { title: "Sett opp bedrift" };

// "Vi setter opp alt for deg": BESTI fills in the business and the price list, the owner only chooses a password
type NewBusinessPageProps = {
    // From "Få et forslag gratis" in /admin/forslag: the name and org number are filled in already
    searchParams: Promise<{ navn?: string; orgnr?: string }>;
};

export default async function NewBusinessPage({ searchParams }: NewBusinessPageProps) {
    const { navn, orgnr } = await searchParams;
    return (
        <>
            <Link href="/admin/bedrifter" className={styles.back}>← Alle bedrifter</Link>
            <h1 className={styles.title}>Sett opp bedrift</h1>
            <p className={styles.muted}>
                Siden lages skjult, med tjenestene fra prislisten, bedriften som eneste ansatt og åpent man–fre 09–17.
                Etterpå sender du lenken til eieren, som velger passord og tar over. Da blir siden synlig.
            </p>
            <SetupForm initial={{ businessName: navn?.slice(0, 200) ?? "", orgNumber: orgnr?.slice(0, 11) ?? "" }}/>
        </>
    );
}
