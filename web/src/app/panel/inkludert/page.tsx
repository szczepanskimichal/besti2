import type { Metadata } from "next";
import LockIcon from "@/components/LockIcon/LockIcon";
import PanelNav from "../PanelNav";
import panel from "../page.module.css";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Alt inkludert",
};

// Tools that fill empty hours and bring regular customers back, with the crystal icons from the rest of the panel
const TOOLS = [
    { icon: "kalender", title: "Venteliste og «Ledig i dag»", text: "Blir en time ledig, får kundene på ventelisten beskjed med en gang." },
    { icon: "bjelle", title: "«Tid for ny time?»", text: "Kundene får en påminnelse når det er tid for neste besøk." },
    { icon: "stjerne", title: "Stempelkort", text: "Faste kunder samler stempler og kommer tilbake." },
    { icon: "kompass", title: "Hvor kommer kundene fra?", text: "Se om bestillingene kom fra Instagram, Google eller QR-plakaten." },
    { icon: "del", title: "Story-bilde med ledige tider", text: "Ett trykk, så har du et ferdig Instagram-bilde med dagens ledige tider og QR-kode." },
    { icon: "hjerte", title: "Anbefal BESTI til en kollega", text: "Del lenken din. Dere får 1 måned gratis per ny bedrift når betaling starter." },
    { icon: "tommel", title: "«Kommer du?» dagen før", text: "Kundene bekrefter med ett trykk, og du ser hvem som ikke har svart." },
    { icon: "kunder", title: "Flytt hit på én kveld", text: "Importer kundelisten og de kommende timene fra systemet dere har i dag." },
    { icon: "gave", title: "Tilbud på e-post", text: "Fyll rolige dager med et tilbud til kundene som har sagt ja." },
    { icon: "krystall", title: "Statistikk for 30 dager, 90 dager og 12 måneder", text: "Se hvordan bedriften vokser over tid." },
];

// Not built yet, shown with a lilac lock and "Kommer"
const COMING = [
    { title: "SMS til faste kunder", text: "Send meldinger som SMS rett fra BESTI." },
    { title: "Flere avdelinger", text: "Alle avdelinger og ansatte samlet i ett panel." },
];

// Everything else every business gets
const INCLUDED = [
    "Kalender", "Nettbestilling", "Kunder", "Ansatte", "Varsler",
    "E-post til faste kunder", "BESTI Duo og Team", "Ukerapporten",
    "Egen bedriftsside", "Galleri", "Ekte vurderinger", "QR-plakat",
    "Statistikk", "Eksport av data",
];

// "Alt inkludert" (replaces BESTI Pro, michal 2026-12-10): one package, every tool for every business.
// Mint = here now, lilac = what comes later. No business gets a better place in the search
export default function IncludedPage() {
    return (
        <main className={`${panel.main} ${styles.page}`}>
            <PanelNav title="Alt inkludert"/>
            <p className={styles.lead}>Alle verktøy er med for alle bedrifter. Ingen ekstra pakker å velge mellom.</p>

            <div className={styles.grid}>
                <section className={styles.info} aria-labelledby="verktoy">
                    <h2 id="verktoy" className={styles.infoTitle}>Verktøy som fyller timene</h2>
                    <ul className={styles.list}>
                        {TOOLS.map((item) => (
                            <li key={item.title}>
                                <span className={styles.icon} aria-hidden="true">
                                    {/* eslint-disable-next-line @next/next/no-img-element -- small SVG icon */}
                                    <img src={`/ikoner/${item.icon}.svg`} alt=""/>
                                </span>
                                <span><b>{item.title}</b>{item.text}</span>
                            </li>
                        ))}
                        {COMING.map((item) => (
                            <li key={item.title}>
                                <span className={styles.lock} aria-hidden="true"><LockIcon/></span>
                                <span><b>{item.title} <span className={styles.soon}>Kommer</span></b>{item.text}</span>
                            </li>
                        ))}
                    </ul>
                    {/* SMS costs money per message, so say it before anyone asks (no price yet) */}
                    <p className={`${styles.small} ${styles.smsNote}`}>
                        SMS betales per melding. Du bestemmer selv et tak per måned. Prisen får du vite før start.
                    </p>
                </section>

                {/* No price yet (michal 2026-11-06): free in the start-up period, the price comes later, and the 30-day promise */}
                <section className={`${styles.card} ${styles.price}`} aria-labelledby="pris">
                    <h2 id="pris" className={`${styles.priceTitle} ${styles.lilacTitle}`}>Pris</h2>
                    <p className={styles.big}>
                        <span className={`${styles.number} ${styles.numberText}`}>Gratis nå</span>
                    </p>
                    <p className={styles.per}>Én pris, alt inkludert</p>
                    <p className={styles.text}>
                        Alt er gratis i oppstartsperioden. Prisen etter den får du vite senere. Du får e-post minst 30 dager før.
                        Ingenting koster noe uten at du har sagt ja.
                    </p>
                </section>

                <section className={`${styles.card} ${styles.center} ${styles.wide}`} aria-labelledby="ogsa">
                    <h2 id="ogsa" className={styles.freeTitle}>Også inkludert</h2>
                    <ul className={styles.freeList}>
                        {INCLUDED.map((item) => <li key={item}>{item}</li>)}
                    </ul>
                    <p className={styles.text}>Alle bedrifter vises på like vilkår i søket.</p>
                </section>
            </div>
        </main>
    );
}
