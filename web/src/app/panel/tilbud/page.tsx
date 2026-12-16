import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getPanelBusiness, getPanelOffers } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate } from "@/lib/format";
import PanelNav from "../PanelNav";
import panel from "../page.module.css";
import loyalty from "../stempelkort/page.module.css";
import OfferForm from "./OfferForm";
import styles from "./page.module.css";

export const metadata: Metadata = { title: "Tilbud" };

// yyyy-mm-dd in Oslo, for the date field
function osloDate(date: Date): string {
    return date.toLocaleDateString("sv-SE", { timeZone: "Europe/Oslo" });
}

type OfferPageProps = {
    searchParams: Promise<{ sendt?: string }>;
};

// "Tilbud": an offer by e-mail to the customers who ticked "Ja, send meg tilbud" when they booked
export default async function OfferPage({ searchParams }: OfferPageProps) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const [offers, business] = await Promise.all([getPanelOffers(token), getPanelBusiness(token)]);
    if (!offers || !business) {
        redirect("/logg-inn");
    }
    const { sendt } = await searchParams;
    const now = new Date();

    return (
        <main className={panel.main}>
            <PanelNav title="Tilbud" active="Del og få kunder"/>
            {sendt && <p className={loyalty.notice} role="status">Tilbudet er sendt til {sendt} {sendt === "1" ? "kunde" : "kunder"}.</p>}

            <section className={loyalty.hero}>
                <p className={loyalty.heroLabel}>Tilbud på e-post</p>
                <div className={styles.numbers}>
                    <p><strong>{offers.subscribers}</strong> {offers.subscribers === 1 ? "kunde vil" : "kunder vil"} ha tilbud</p>
                    <p><strong>{offers.sentThisMonth} av {offers.maxPerMonth}</strong> sendt denne måneden</p>
                </div>
                <p className={loyalty.lead}>
                    Fyll rolige dager med et tilbud. Det går bare til kunder som krysset av for «Ja, send meg tilbud» da
                    de bestilte, og hver e-post har en lenke for å melde seg av.
                </p>
                {offers.blocked && <p className={loyalty.small}>{offers.blocked}</p>}
            </section>

            <section className={loyalty.section}>
                <h2 className={loyalty.sectionTitle}>Nytt tilbud</h2>
                <OfferForm businessName={business.name} subscribers={offers.subscribers} canSend={offers.canSend}
                           today={osloDate(now)} lastDay={osloDate(new Date(now.getTime() + 90 * 86_400_000))}/>
            </section>

            {offers.history.length > 0 && (
                <section className={loyalty.section}>
                    <h2 className={loyalty.sectionTitle}>Sendt</h2>
                    <ul className={styles.history}>
                        {offers.history.map((offer) => (
                            <li key={offer.id}>
                                <p className={styles.historyTitle}>{offer.title}</p>
                                <p className={loyalty.small}>
                                    {formatDate(offer.createdUtc)} · {offer.recipients} {offer.recipients === 1 ? "kunde" : "kunder"}
                                    {offer.validUntil && ` · gjelder til ${offer.validUntil.split("-").reverse().join(".")}`}
                                </p>
                            </li>
                        ))}
                    </ul>
                </section>
            )}
        </main>
    );
}
