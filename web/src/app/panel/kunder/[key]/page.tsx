import type { Metadata } from "next";
import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { getPanelBusiness, getPanelCustomer } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { statusLabels } from "@/lib/bookingStatus";
import { formatDate, formatTime } from "@/lib/format";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { removeCustomerAction } from "../actions";
import CustomerNoteForm from "./CustomerNoteForm";
import panel from "../../page.module.css";
import styles from "../page.module.css";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import ShareButton from "@/components/ShareButton/ShareButton";
import CopyButton from "@/components/CopyButton/CopyButton";
import { SITE_URL } from "@/lib/site";

export const metadata: Metadata = { title: "Kundekort" };

const kroner = new Intl.NumberFormat("nb-NO", { maximumFractionDigits: 0 });

type CustomerPageProps = {
    params: Promise<{ key: string }>;
    searchParams: Promise<{ lagret?: string; "lagt-til"?: string }>;
};

// One customer: contact, every visit here, what they spent, and the business's own note
export default async function CustomerPage({ params, searchParams }: CustomerPageProps) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const { key } = await params;
    const [card, business] = await Promise.all([getPanelCustomer(token, decodeURIComponent(key)), getPanelBusiness(token)]);
    if (!card) {
        notFound();
    }
    const { lagret, "lagt-til": added } = await searchParams;
    const customer = card.customer;
    // "Inviter til nettbooking": the business sends it itself from its own phone (share sheet), BESTI sends nothing
    const bookingPath = business ? `/${business.slug}` : null;
    const firstName = customer.name.trim().split(/\s+/)[0];
    const inviteText = business
        ? `Hei ${firstName}! Nå kan du bestille time hos ${business.name} på nett, når det passer deg:`
        : "";

    return (
        <main className={panel.main}>
            <Link href="/panel/kunder" className={styles.back}>← Alle kunder</Link>
            <h1 className={panel.title}>{customer.name}</h1>
            <p className={panel.customer}>
                <a href={`tel:${customer.phone}`}>{customer.phone}</a>
                {customer.email && <> · <a href={`mailto:${customer.email}`}>{customer.email}</a></>}
            </p>
            <p className={styles.facts}>
                <span>{customer.visits} besøk</span>
                <span>ca. {kroner.format(card.spentNok)} kr totalt</span>
                {customer.noShows > 0 && <span className={styles.noShow}>Møtte ikke: {customer.noShows}</span>}
                <span>
                    {customer.hasAccount ? "Har BESTI-konto" : customer.imported ? "Lagt til eller importert av dere" : "Lagt inn av dere"}
                </span>
            </p>
            {/* Right under the name, where the business is looking after saving */}
            {added && <p className={styles.saved} role="status">Kunden er lagt til.</p>}

            {!customer.hasAccount && business && bookingPath && (
                <section className={panel.card} aria-labelledby="inviter">
                    <h2 id="inviter" className={styles.cardTitle}>Inviter til nettbooking</h2>
                    {business.isHidden ? (
                        <p className={styles.noteHint}>
                            Når BESTI har godkjent siden deres, kan dere sende kunden lenken herfra.
                        </p>
                    ) : (
                        <>
                            <p className={styles.noteHint}>
                                Send kunden lenken til siden deres på SMS, Messenger, WhatsApp eller det dere bruker.
                                Meldingen sendes fra deres egen telefon, ikke fra BESTI. Når kunden bestiller på nett,
                                lager kunden en BESTI-konto og får et eget kort i Kunder.
                            </p>
                            <p className={styles.invitePreview}>{inviteText} {SITE_URL}{bookingPath}</p>
                            <div className={styles.importActions}>
                                <ShareButton path={bookingPath} title={business.name} text={inviteText}
                                             label="Send bookinglenke til kunden" className={styles.saveButton}/>
                                <CopyButton text={`${inviteText} ${SITE_URL}${bookingPath}`} label="Kopier meldingen"
                                            className={panel.secondaryButton}/>
                            </div>
                        </>
                    )}
                </section>
            )}

            <section className={panel.card} aria-labelledby="notat">
                <h2 id="notat" className={styles.cardTitle}>Notat (bare for dere)</h2>
                {lagret && <p className={styles.saved} role="status">Notatet er lagret.</p>}
                <CustomerNoteForm customerKey={customer.key} note={card.note ?? ""}/>
                {card.noteUpdatedUtc && <p className={panel.muted}>Sist endret {formatDate(card.noteUpdatedUtc)}</p>}
            </section>

            {customer.imported ? (
                <section className={panel.card} aria-labelledby="fjern">
                    <h2 id="fjern" className={styles.cardTitle}>Ikke bestilt hos dere i BESTI ennå</h2>
                    <p className={styles.noteHint}>
                        Dere la inn denne kunden selv, for hånd eller fra kundelisten. Er kunden ikke deres lenger,
                        eller vil kunden ikke være med, kan dere fjerne kunden og notatet.
                    </p>
                    <form action={removeCustomerAction} className={styles.importActions}>
                        <input type="hidden" name="key" value={customer.key}/>
                        <SubmitButton className={panel.dangerButton} pendingText="Fjerner…">Fjern fra Kunder</SubmitButton>
                    </form>
                </section>
            ) : <h2 className={panel.sectionTitle}>Timer</h2>}
            <ul className={panel.list}>
                {card.visits.map((visit) => (
                    <li key={visit.id} className={panel.card}>
                        <div className={panel.cardHeader}>
                            <p className={panel.when}>{formatDate(visit.startUtc)}, {formatTime(visit.startUtc)}</p>
                            <span className={`${panel.status} ${panel[visit.status] ?? ""}`}>
                                {statusLabels[visit.status] ?? visit.status}
                            </span>
                        </div>
                        <p className={panel.service}>
                            <CrystalIcon name="stjerne"/> {visit.serviceName} hos {visit.employeeName}
                            {visit.priceNok !== null && ` · ${kroner.format(visit.priceNok)} kr`}
                        </p>
                        {visit.customerNote && <p className={panel.note}><CrystalIcon name="snakkeboble"/> {visit.customerNote}</p>}
                    </li>
                ))}
            </ul>
        </main>
    );
}
