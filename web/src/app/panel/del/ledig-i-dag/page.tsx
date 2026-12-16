import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { getToken } from "@/lib/auth";
import { SITE_URL } from "@/lib/site";
import CopyButton from "@/components/CopyButton/CopyButton";
import PanelNav from "../../PanelNav";
import panel from "../../page.module.css";
import share from "../page.module.css";
import ShareStoryButton from "./ShareStoryButton";
import { MAX_TIMES, loadStory, parseDay } from "./storyData";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Ledig i dag",
};

type StoryPageProps = {
    searchParams: Promise<{ tjeneste?: string; dag?: string }>;
};

// "Ledig i dag": pick a service (and today or tomorrow), see the story picture, share it. The picture is made
// fresh from the calendar every time, so it never shows a time that is already taken
export default async function StoryPage({ searchParams }: StoryPageProps) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/panel/del/ledig-i-dag");
    }
    const query = await searchParams;
    const day = parseDay(query.dag);
    const story = await loadStory(token, query.tjeneste, day);
    if (!story) {
        redirect("/logg-inn?neste=/panel/del/ledig-i-dag");
    }
    const { business, data } = story;
    const here = (change: { tjeneste?: string; dag?: string }) => `/panel/del/ledig-i-dag?${new URLSearchParams({
        tjeneste: change.tjeneste ?? data?.service.id ?? "", dag: change.dag ?? day,
    })}`;
    const picture = data ? `/panel/del/ledig-i-dag/bilde?${new URLSearchParams({ tjeneste: data.service.id, dag: day })}` : "";
    const storyLink = `${SITE_URL}/${business.slug}?utm_source=instagram`;

    return (
        <main className={`${panel.main} ${share.page}`}>
            <PanelNav title="Ledig i dag" active="Del og få kunder"/>
            <p className={share.lead}>
                Et ferdig bilde til Instagram Story med de ledige tidene, navnet og QR-koden. Lages på nytt fra kalenderen
                hver gang, så det viser bare tider som faktisk er ledige.
            </p>
            <p><Link href="/panel/del">← Del og få kunder</Link></p>

            {!data ? (
                <p className={share.waiting} role="status">
                    Legg til en tjeneste først, så kan BESTI vise de ledige tidene. <Link href="/panel/tjenester">Tjenester →</Link>
                </p>
            ) : (
                <div className={styles.layout}>
                    <section className={share.card}>
                        <h2 className={share.cardTitle}>Hvilken dag?</h2>
                        <div className={styles.choices}>
                            <Link href={here({ dag: "idag" })} aria-current={day === "idag" ? "true" : undefined}
                                  className={`${share.pill} ${day === "idag" ? share.pillLit : ""}`}>I dag</Link>
                            <Link href={here({ dag: "imorgen" })} aria-current={day === "imorgen" ? "true" : undefined}
                                  className={`${share.pill} ${day === "imorgen" ? share.pillLit : ""}`}>I morgen</Link>
                        </div>
                        <h2 className={share.cardTitle}>Hvilken tjeneste?</h2>
                        <div className={styles.choices}>
                            {business.services.map((service) => (
                                <Link key={service.id} href={here({ tjeneste: service.id })}
                                      aria-current={service.id === data.service.id ? "true" : undefined}
                                      className={`${share.pill} ${service.id === data.service.id ? share.pillLit : ""}`}>
                                    {service.name}
                                </Link>
                            ))}
                        </div>
                        <p className={share.small}>Tidene gjelder alle ansatte: står to ledige samtidig, vises tiden én gang.</p>

                        {data.times.length === 0 ? (
                            <p className={share.waiting} role="status">
                                Ingen ledige tider for {data.service.name} {day === "imorgen" ? "i morgen" : "i dag"}.
                                Prøv en annen tjeneste{day === "idag" ? " eller i morgen" : ""}.
                            </p>
                        ) : (
                            <>
                                <p className={share.text}>
                                    {data.times.length} ledige {data.times.length === 1 ? "tid" : "tider"}
                                    {data.times.length > MAX_TIMES ? ` (bildet viser de ${MAX_TIMES} første)` : ""}.
                                </p>
                                <h2 className={share.cardTitle}>Slik legger du den ut</h2>
                                <ol className={styles.howTo}>
                                    <li>Trykk «Del bildet» og velg Instagram (eller last det ned og velg det i Instagram).</li>
                                    <li>Legg til et «Lenke»-klistremerke i storyen og lim inn lenken under.</li>
                                    <li>Del. Kundene trykker på lenken eller skanner QR-koden og bestiller selv.</li>
                                </ol>
                                <div className={share.actions}>
                                    <ShareStoryButton src={picture} className={share.saveButton}/>
                                    <a href={picture} download="ledig-i-dag.png" className={`${share.pill} ${share.pillLit}`}>Last ned</a>
                                    <CopyButton text={storyLink} label="Kopier lenken" className={`${share.pill} ${share.pillLit}`}/>
                                </div>
                            </>
                        )}
                    </section>

                    {data.times.length > 0 && (
                        <section className={styles.preview} aria-label="Slik ser bildet ut">
                            {/* eslint-disable-next-line @next/next/no-img-element -- the generated PNG itself, not a photo */}
                            <img src={picture} alt={`Story-bilde: ledige tider ${day === "imorgen" ? "i morgen" : "i dag"} hos ${business.name}`}
                                 width={1080} height={1920}/>
                        </section>
                    )}
                </div>
            )}
        </main>
    );
}
