import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { getPanelBusiness, getPanelQr } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { SITE_URL } from "@/lib/site";
import { getInitials } from "@/components/BusinessLogo/BusinessLogo";
import PrintButton from "../plakat/PrintButton";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Vindusdekal",
};

type Props = { searchParams: Promise<{ stil?: string; besti?: string }> };

// A 15 × 15 cm sticker for the salon window: people walking past scan it and book straight away.
// The salon's own name and logo come first; BESTI is only a small line at the bottom (and can be hidden).
// "Mørk" = BESTI's night sky with aurora, "Lys" = white, which saves ink
export default async function WindowStickerPage({ searchParams }: Props) {
    const query = await searchParams;
    const light = query.stil === "lys";
    const hideBesti = query.besti === "nei";
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const [business, qr] = await Promise.all([getPanelBusiness(token), getPanelQr(token, "svg")]);
    if (!business || !qr) {
        redirect("/logg-inn");
    }
    const shortLink = `${SITE_URL}/${business.slug}`.replace(/^https?:\/\//, "");

    // The choices are kept in the address, so the two switches never undo each other
    const href = (stil: boolean, besti: boolean) => {
        const params = new URLSearchParams();
        if (stil) {
            params.set("stil", "lys");
        }
        if (!besti) {
            params.set("besti", "nei");
        }
        return params.size > 0 ? `/panel/del/vindusdekal?${params}` : "/panel/del/vindusdekal";
    };

    return (
        // print-page: globals.css hides the header, footer and background when printing
        <main className={`${styles.main} print-page`}>
            <div className={styles.toolbar}>
                <div className={styles.toolbarTop}>
                    <h1 className={styles.title}>Vindusdekal</h1>
                    <Link href="/panel/del" className={styles.back}>← Tilbake</Link>
                </div>
                <div className={styles.choices}>
                    <div className={styles.styles} role="group" aria-label="Utseende">
                        <Link href={href(false, !hideBesti)} aria-current={light ? undefined : "page"}>Mørk</Link>
                        <Link href={href(true, !hideBesti)} aria-current={light ? "page" : undefined}>Lys (sparer blekk)</Link>
                    </div>
                    <div className={styles.styles} role="group" aria-label="BESTI nederst">
                        <Link href={href(light, true)} aria-current={hideBesti ? undefined : "page"}>Med «Booking via BESTI»</Link>
                        <Link href={href(light, false)} aria-current={hideBesti ? "page" : undefined}>Uten</Link>
                    </div>
                </div>
                <PrintButton className={styles.printButton}/>
                <p className={styles.hint}>
                    Skriv ut i full størrelse (15 × 15 cm, «Faktisk størrelse» og «Ingen marger»). Fest den på innsiden
                    av vinduet med teksten ut, eller skriv ut på selvklebende folie. Koden kan skannes fra 1–1,5 meter.
                </p>
            </div>

            <article className={light ? styles.sheet : `${styles.sheet} ${styles.dark}`}>
                {business.logoUrl ? (
                    // eslint-disable-next-line @next/next/no-img-element -- our own resized WebP from the API
                    <img src={business.logoUrl} alt="" className={styles.logo}/>
                ) : (
                    <span className={styles.initials} aria-hidden="true">{getInitials(business.name)}</span>
                )}
                <p className={styles.name}>{business.name}</p>
                <h2 className={styles.heading}>Bestill time her</h2>
                {/* The QR code stays black on white in both looks: phones read that best */}
                <div className={styles.qrBox}>
                    {/* eslint-disable-next-line @next/next/no-img-element -- a small data: image from our own API */}
                    <img src={qr} alt={`QR-kode til ${shortLink}`} className={styles.qr}/>
                </div>
                <p className={styles.scan}>Skann med kameraet · ledige tider døgnet rundt</p>
                <p className={styles.link}>{shortLink}</p>
                {!hideBesti && (
                    <p className={styles.besti}>
                        {/* eslint-disable-next-line @next/next/no-img-element -- small print logo */}
                        <img src="/logo/besti-f1.svg" alt="" className={styles.bestiIcon}/>
                        Booking via BESTI
                    </p>
                )}
            </article>
        </main>
    );
}
