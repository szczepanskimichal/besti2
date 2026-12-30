import type { Metadata } from "next";
import type { ReactNode } from "react";
import Link from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import { getReferrer } from "@/lib/api";
import { DEMO_PAGES } from "@/lib/demoPages";
import ProposalForm from "@/components/ProposalForm/ProposalForm";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "For bedrifter",
    description: "Timebestilling uten provisjon, med alt inkludert og gratis i oppstartsperioden. Vi setter opp siden for dere: send oss prislisten.",
    alternates: { canonical: "/for-bedrifter" },
};

// Every promise on this page must be true in the code and in the terms (vilkår). No prices and no names of
// other booking systems here: when prices come, the terms say how businesses are told first
// "Skriv til oss": a question to post@ (no phone number, everything goes through e-mail)
const QUESTION_MAIL = `mailto:post@bestiapp.no?${new URLSearchParams({
    subject: "Spørsmål om BESTI",
    body: "Hei!\n\nBedrift:\nSpørsmål:\n",
}).toString().replace(/\+/g, "%20")}`;

// code = "Anbefal BESTI": the colleague's code goes with the mail, so we can link the two when we set it up
function priceListMail(code: string | null) {
    return `mailto:post@bestiapp.no?${new URLSearchParams({
        subject: "Prisliste til BESTI",
        body: "Hei!\n\nVi vil gjerne prøve BESTI. Her er prislisten vår (legg ved bilde, PDF eller lenke).\n\n" +
            "Bedriftens navn:\nOrganisasjonsnummer:\nAdresse:\nTelefon:\nAnsatte:\n" +
            (code ? `Anbefalt av kode: ${code}\n` : ""),
    }).toString().replace(/\+/g, "%20")}`;
}
const INSTAGRAM = "https://www.instagram.com/bestiapp.no/";

type IconName = Parameters<typeof CrystalIcon>[0]["name"];

const INCLUDED: { icon: IconName; title: string; text: string }[] = [
    { icon: "pinne", title: "Nettbestilling", text: "Egen side med tjenester, priser, bilder og ledige tider." },
    { icon: "notatblokk", title: "Kalender for hele teamet", text: "Dag, uke, måned og plan. Pauser, fri og telefonbestillinger." },
    { icon: "bjelle", title: "Påminnelser", text: "E-post dagen før og varsel på telefonen to timer før." },
    { icon: "tommel", title: "«Kommer du?»", text: "Kunden bekrefter med ett trykk. Dere ser hvem som ikke har svart." },
    { icon: "advarsel", title: "Venteliste", text: "Blir en tid ledig, får kundene som venter beskjed med en gang." },
    { icon: "snakkeboble", title: "Meldinger", text: "Snakk med kunden om timen, også med bilde." },
    { icon: "stempelkort", title: "Stempelkort", text: "Faste kunder samler stempler av seg selv." },
    { icon: "gave", title: "Tilbud på e-post", text: "Til kundene som har sagt ja, høyst to i måneden." },
    { icon: "del", title: "Story-bilde med ledige tider", text: "Ferdig bilde til Instagram med dagens ledige tider og QR-kode." },
    { icon: "kompass", title: "Statistikk", text: "Omsetning, travle dager og hvor kundene kommer fra." },
    { icon: "hjerte", title: "Bestill sammen", text: "Venner og grupper bestiller timer side om side." },
    { icon: "feiring", title: "Flytt hit på én kveld", text: "Importer kundelisten og de kommende timene fra en fil." },
];

const FAQ: { q: string; a: ReactNode }[] = [
    {
        q: "Må vi ha organisasjonsnummer?",
        a: <>Nei. Har du ikke organisasjonsnummer ennå, kan du bruke BESTI likevel, også hvis du jobber hjemmefra.
            Med organisasjonsnummer sjekker vi bedriften i Brønnøysundregistrene, og siden får merket
            «Verifisert bedrift». Uten nummer ser vi over siden før den vises for kunder. Du har selv ansvaret for
            registrering, skatt og mva. <Link href="/vilkar">Les vilkårene</Link>.</>,
    },
    {
        q: "Hva koster BESTI?",
        a: <>Ingenting i oppstartsperioden. Kunder som bestiller via deres egen lenke, QR-kode eller Instagram er
            deres kunder, og BESTI tar aldri provisjon på dem. Innfører vi priser, får dere beskjed
            på e-post minst 30 dager før, og ingen bedrift betaler noe uten å ha godtatt det. Ingenting går automatisk
            over til betalt. <Link href="/vilkar">Les vilkårene</Link>.</>,
    },
    {
        q: "Er det bindingstid?",
        a: <>Nei. Dere kan slette bedriften når som helst i panelet. Avlys kommende timer først, så får kundene beskjed.</>,
    },
    {
        q: "Vi bruker et annet system i dag. Hvordan flytter vi?",
        a: <>Last ned kundelisten som CSV fra systemet dere har i dag, og last den opp under Kunder → Importer kunder.
            Har filen dato og klokkeslett, kommer de kommende timene rett inn i kalenderen. Kundene får ingen e-post
            fra oss når dere importerer. Vil dere heller at vi gjør det, send oss filen.</>,
    },
    {
        q: "Må kundene laste ned en app?",
        a: <>Nei. BESTI virker i nettleseren på mobil og PC. Kundene lager en konto med e-post eller Google, og kan
            legge BESTI på hjemskjermen hvis de vil.</>,
    },
    {
        q: "Sender dere SMS?",
        a: <>Ikke ennå. I dag får kundene bekreftelse og påminnelse på e-post og varsel på telefonen. SMS kommer senere,
            og da betaler dere bare for meldingene dere sender.</>,
    },
    {
        q: "Hvem eier kundene og dataene?",
        a: <>Dere. BESTI er databehandler, og databehandleravtalen står i <Link href="/vilkar#databehandleravtale">vilkårene</Link>.
            Dataene ligger på servere i EU. Vi selger aldri personopplysninger og bruker ingen sporing eller reklame.
            Se <Link href="/personvern">personvern</Link>.</>,
    },
    {
        q: "Hvem kan bruke BESTI?",
        a: <>Alle bedrifter i Norge som jobber med timer, med eller uten organisasjonsnummer: frisør og barber, negler, vipper og
            bryn, hudpleie, massasje, tatovering, fotpleie, trening, bilverksted, fotograf og mye mer. Helsetjenester
            som lege, tannlege og psykolog er ikke med ennå.</>,
    },
    {
        q: "Hva ser kundene?",
        a: <>En side med navn, bilder, tjenester, priser, ansatte, åpningstider og vurderinger, og ledige tider rett
            under. Se eksempler: {DEMO_PAGES.map((demo, i) => (
                <span key={demo.slug}>{i > 0 && ", "}<Link href={`/${demo.slug}`} data-umami-event="fb-demo"
                    data-umami-event-bransje={demo.label} data-umami-event-plass="faq">{demo.label}</Link></span>
            ))}.</>,
    },
];

// "For bedrifter": the page every message and e-mail to businesses links to. Same aurora, glass cards and mint
// buttons as the rest of BESTI; the pictures are real screenshots of the app
type ForBusinessesProps = {
    // forslag = which button opened "Få et forslag gratis" (topp/bunn/sticky, forside = link on the start page), counted when the request is sent
    searchParams: Promise<{ verv?: string; forslag?: string }>;
};

export default async function ForBusinessesPage({ searchParams }: ForBusinessesProps) {
    // "Anbefal BESTI til en kollega": /for-bedrifter?verv=CODE carries the code on to the sign-up
    const { verv, forslag } = await searchParams;
    const referrer = verv ? await getReferrer(verv) : null;
    const code = referrer ? verv!.trim().toUpperCase() : null;
    const register = code ? `/registrer-bedrift?${new URLSearchParams({ verv: code })}` : "/registrer-bedrift";
    const mail = priceListMail(code);
    // The form further down; the button says where it was opened from (the colleague's code stays in the address)
    const proposal = (place: string) => `/for-bedrifter?${new URLSearchParams({ ...(code ? { verv: code } : {}), forslag: place })}#forslag`;
    const proposalPlace = forslag === "topp" || forslag === "bunn" || forslag === "sticky" || forslag === "forside" ? forslag : "midt";
    return (
        <main className={styles.main}>
            <section className={styles.hero}>
                <div className={styles.heroText}>
                    {referrer ? (
                        <p className={styles.referred}><CrystalIcon name="hjerte"/> {referrer} anbefaler BESTI til dere</p>
                    ) : (
                        <p className={styles.eyebrow}>For bedrifter</p>
                    )}
                    <h1 className={styles.title}>Kundene bestiller selv. Dere gjør jobben.</h1>
                    <p className={styles.lead}>
                        Timebestilling for alle som jobber med timer. Uten provisjon, med alle verktøy inkludert.
                    </p>
                    <ul className={styles.chips} aria-label="Kort fortalt">
                        <li>0 % provisjon</li>
                        <li>Alt inkludert</li>
                        <li>Gratis i oppstartsperioden</li>
                        <li>Ingen bindingstid</li>
                        <li>Uten org.nr. også</li>
                    </ul>
                    {/* The easy way first: most owners do not want to fill in a sign-up, so we make the page for them */}
                    <div className={styles.ctas}>
                        <Link href={proposal("topp")} className={styles.primary} data-umami-event="fb-forslag-open"
                              data-umami-event-plass="topp">Vi lager siden for deg – gratis</Link>
                    </div>
                    <ol className={styles.miniSteps} aria-label="Slik gjør vi det">
                        <li><span aria-hidden="true">1</span>Send oss navnet (og Instagram)</li>
                        <li><span aria-hidden="true">2</span>Vi lager bookingsiden på 24 timer</li>
                        <li><span aria-hidden="true">3</span>Du ser den og sier ja – ingen binding</li>
                    </ol>
                    <p className={styles.selfLink}>
                        <strong>Har du ikke organisasjonsnummer ennå? Ikke noe problem.</strong> Du kan bruke BESTI likevel.
                    </p>
                    <p className={styles.selfLink}>
                        Vil du heller gjøre det selv? <Link href={register} data-umami-event="fb-registrer"
                                                            data-umami-event-plass="topp">Registrer bedriften selv</Link>
                    </p>
                    {/* One example page per kind of business, so everyone sees a page like their own */}
                    <div className={styles.demoLink}>
                        <p>Vil du se hvordan det ser ut? Se en eksempelside:</p>
                        <ul className={styles.demoPages}>
                            {DEMO_PAGES.map((demo) => (
                                <li key={demo.slug}><Link href={`/${demo.slug}`} data-umami-event="fb-demo" data-umami-event-bransje={demo.label}
                                                         data-umami-event-plass="topp">{demo.label} →</Link></li>
                            ))}
                        </ul>
                    </div>
                </div>
                {/* What the customer sees behind, what the business sees in front */}
                <div className={styles.phones} aria-hidden="true">
                    {/* eslint-disable-next-line @next/next/no-img-element -- static screenshot, already sized */}
                    <img src="/for-bedrifter/side.webp" alt="" width={600} height={1298} className={styles.phoneBack}/>
                    {/* eslint-disable-next-line @next/next/no-img-element -- static screenshot, already sized */}
                    <img src="/for-bedrifter/panel-mobil.webp" alt="" width={600} height={1298} className={styles.phoneFront}/>
                </div>
            </section>

            <section id="vi-setter-opp" className={styles.setup} aria-labelledby="setup-title">
                <p className={styles.eyebrow}>Ingen jobb for dere</p>
                <h2 id="setup-title" className={styles.h2}>Vi setter opp alt for dere</h2>
                <p className={styles.sectionLead}>
                    Dere slipper å skrive inn tjenester og priser selv. Fortell oss hvem dere er, så gjør vi resten.
                </p>
                <ol className={styles.steps}>
                    <li>
                        <span className={styles.stepNumber} aria-hidden="true">1</span>
                        <strong>Fortell oss hvem dere er</strong>
                        <span>Navn og Instagram eller nettside holder. Prisene finner vi der, eller dere sender prislisten.</span>
                    </li>
                    <li>
                        <span className={styles.stepNumber} aria-hidden="true">2</span>
                        <strong>Vi lager siden</strong>
                        <span>Tjenester, priser, varighet, ansatte og åpningstider. Klar til å bestille.</span>
                    </li>
                    <li>
                        <span className={styles.stepNumber} aria-hidden="true">3</span>
                        <strong>Dere tar over</strong>
                        <span>Dere får en lenke, ser siden og velger passord hvis dere liker den.</span>
                    </li>
                </ol>
                <div id="forslag" className={styles.proposal}>
                    <ProposalForm source="for-bedrifter" place={proposalPlace}/>
                </div>
                <p className={styles.orSend}>Eller send prislisten selv:</p>
                <div className={styles.ctas}>
                    <a href={mail} className={styles.secondary} data-umami-event="fb-prisliste" data-umami-event-plass="midt">Send prislisten på e-post</a>
                    <a href={INSTAGRAM} className={styles.secondary} target="_blank" rel="noopener noreferrer"
                       data-umami-event="fb-instagram">
                        Send på Instagram
                    </a>
                </div>
            </section>

            <section className={styles.feature}>
                <div className={styles.featureText}>
                    <h2 className={styles.h2}>Bestilling døgnet rundt, uten telefon og DM</h2>
                    <ul className={styles.points}>
                        <li>Kundene ser ledige tider og bestiller selv, også kl. 23.</li>
                        <li>Bekreftelse og påminnelse går av seg selv.</li>
                        <li>Dere velger fristen for gratis avbestilling, og om timer bekreftes automatisk.</li>
                        <li>«Bestill»-knapp på Instagram, Google og QR-plakat ved kassen.</li>
                    </ul>
                </div>
                <figure className={styles.shot}>
                    {/* eslint-disable-next-line @next/next/no-img-element -- static screenshot, already sized */}
                    <img src="/for-bedrifter/bestill.webp" alt="Kunden velger dag og ledig tid på mobilen"
                         width={600} height={1179} loading="lazy" className={styles.phoneShot}/>
                </figure>
            </section>

            <section className={`${styles.feature} ${styles.featureWide}`}>
                <div className={styles.featureText}>
                    <h2 className={styles.h2}>En kalender som holder orden</h2>
                    <ul className={styles.points}>
                        <li>Hele teamet i én kalender: dag, uke, måned og plan.</li>
                        <li>Flytt, avlys eller legg inn telefonbestillinger på sekunder.</li>
                        <li>Pauser, fri og blokkert tid, så ingen booker når dere ikke er der.</li>
                        <li>Fungerer like godt på mobilen som på PC-en ved kassen.</li>
                    </ul>
                </div>
                <figure className={styles.shot}>
                    {/* eslint-disable-next-line @next/next/no-img-element -- static screenshot, already sized */}
                    <img src="/for-bedrifter/kalender.webp" alt="Dagsvisning i kalenderen med to ansatte"
                         width={1400} height={1446} loading="lazy" className={styles.screenShot}/>
                </figure>
            </section>

            <section className={styles.feature}>
                <div className={styles.featureText}>
                    <h2 className={styles.h2}>Færre tomme timer</h2>
                    <ul className={styles.points}>
                        <li>«Kommer du?» dagen før: kunden svarer med ett trykk, og dere ser hvem som ikke har svart.</li>
                        <li>Avlyser noen, får kundene på ventelisten beskjed med en gang.</li>
                        <li>Ledig i dag? Lag et ferdig story-bilde med tidene og del det på Instagram.</li>
                    </ul>
                </div>
                <figure className={`${styles.shot} ${styles.pair}`}>
                    {/* eslint-disable-next-line @next/next/no-img-element -- static screenshot, already sized */}
                    <img src="/for-bedrifter/kommer.webp" alt="En time der kunden ikke har svart på «Kommer du?»"
                         width={720} height={724} loading="lazy" className={styles.screenShot}/>
                    {/* eslint-disable-next-line @next/next/no-img-element -- static screenshot, already sized */}
                    <img src="/for-bedrifter/story.webp" alt="Story-bilde med ledige tider og QR-kode"
                         width={540} height={960} loading="lazy" className={styles.storyShot}/>
                </figure>
            </section>

            <section className={styles.included} aria-labelledby="included-title">
                <p className={styles.eyebrow}>Ingen ekstra pakker</p>
                <h2 id="included-title" className={styles.h2}>Alt er inkludert</h2>
                <ul className={styles.grid}>
                    {INCLUDED.map((item) => (
                        <li key={item.title} className={styles.tile}>
                            <CrystalIcon name={item.icon}/>
                            <strong>{item.title}</strong>
                            <span>{item.text}</span>
                        </li>
                    ))}
                </ul>
            </section>

            <section className={styles.faq} aria-labelledby="faq-title">
                <h2 id="faq-title" className={styles.h2}>Spørsmål og svar</h2>
                {FAQ.map((item) => (
                    <details key={item.q} className={styles.question}>
                        <summary>{item.q}</summary>
                        <p>{item.a}</p>
                    </details>
                ))}
            </section>

            <section className={styles.final}>
                <h2 className={styles.h2}>Klare til å prøve?</h2>
                <p className={styles.sectionLead}>Registrer dere på et par minutter, eller la oss lage siden for dere.</p>
                <div className={styles.ctas}>
                    <Link href={register} className={styles.primary} data-umami-event="fb-registrer"
                          data-umami-event-plass="bunn">Registrer bedriften gratis</Link>
                    <Link href={proposal("bunn")} className={styles.secondary} data-umami-event="fb-forslag-open"
                          data-umami-event-plass="bunn">Få en ferdig side gratis</Link>
                </div>
                <p className={styles.ask}>
                    Lurer dere på noe? <a href={QUESTION_MAIL} data-umami-event="fb-skriv-til-oss">Skriv til oss</a>,
                    så svarer vi samme dag.
                </p>
            </section>
            {/* Phones: the same easy way always one tap away at the bottom of the screen */}
            <div className={styles.stickyCta}>
                <Link href={proposal("sticky")} className={styles.primary} data-umami-event="fb-forslag-open"
                      data-umami-event-plass="sticky">Vi lager siden for deg – gratis</Link>
            </div>
        </main>
    );
}
