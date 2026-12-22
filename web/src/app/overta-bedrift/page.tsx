import type { Metadata } from "next";
import Link from "next/link";
import { getOwnerInvite } from "@/lib/api";
import { formatLength, formatPrice } from "@/lib/format";
import { privatePage } from "@/lib/site";
import TakeOverForm from "./TakeOverForm";
import styles from "../registrer-bedrift/page.module.css";
import own from "./page.module.css";

export const metadata: Metadata = {
    title: "Ta over bedriftssiden",
    robots: privatePage,
};

type TakeOverPageProps = {
    searchParams: Promise<{ kode?: string }>;
};

// The link in "… er klar på BESTI": the owner sees what BESTI set up, chooses a password and the page is theirs
export default async function TakeOverPage({ searchParams }: TakeOverPageProps) {
    const { kode } = await searchParams;
    const code = kode && /^[A-Za-z0-9_-]{10,100}$/.test(kode) ? kode : null;
    const invite = code ? await getOwnerInvite(code).catch(() => null) : null;

    if (!code || !invite) {
        return (
            <main className={styles.main}>
                <h1 className={styles.title}>Lenken virker ikke</h1>
                <p className={own.text}>
                    Lenken er ugyldig, utløpt eller allerede brukt. Har du tatt over siden, kan du{" "}
                    <Link href="/logg-inn">logge inn</Link>. Ellers skriv til{" "}
                    <a href="mailto:post@bestiapp.no">post@bestiapp.no</a>, så sender vi en ny.
                </p>
            </main>
        );
    }

    return (
        <main className={styles.main}>
            <h1 className={styles.title}>{invite.businessName} er klar</h1>
            <p className={styles.lead}>Vi har satt opp siden for dere</p>
            <p className={own.text}>
                Se over tjenestene, velg et passord, så er siden deres og kundene kan bestille. Alt kan endres
                i panelet etterpå: priser, åpningstider, ansatte og bilder.
            </p>

            <section className={own.card} aria-labelledby="tjenester">
                <h2 id="tjenester" className={own.cardTitle}>Tjenester</h2>
                <ul className={own.services}>
                    {invite.services.map((service) => (
                        <li key={service.name}>
                            <span className={own.serviceName}>{service.name}</span>
                            <span className={own.serviceFacts}>
                                {formatLength(service.durationMinutes)} · {formatPrice(service.priceNok, service.priceType)}
                            </span>
                        </li>
                    ))}
                </ul>
                <p className={own.muted}>
                    {invite.address}, {invite.postalCode} {invite.city} · Åpent man–fre 09–17 til dere endrer det
                </p>
            </section>

            <TakeOverForm code={code} email={invite.email} needsPhone={invite.needsPhone}/>
        </main>
    );
}
