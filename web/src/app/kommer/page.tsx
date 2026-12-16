import type { Metadata } from "next";
import Link from "next/link";
import { getAttendance } from "@/lib/api";
import { formatDate, formatTime } from "@/lib/format";
import { privatePage } from "@/lib/site";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import { confirmAttendanceAction } from "./actions";
// The same card, crystal and buttons as "Passer den nye tiden?", so the pages behind e-mail links feel like one
import confirm from "../[slug]/bestill/bekreftet/page.module.css";
import styles from "../ny-tid/page.module.css";

export const metadata: Metadata = {
    title: "Kommer du?",
    robots: privatePage,
};

type AttendancePageProps = {
    searchParams: Promise<{ token?: string; svar?: string }>;
};

// The crystal with a check mark, when the yes is saved
function CheckBadge() {
    return (
        <div className={confirm.badge} aria-hidden="true">
            <span className={confirm.halo}/>
            <span className={confirm.burst}/>
            {/* eslint-disable-next-line @next/next/no-img-element -- static SVG with the glow baked in */}
            <img src="/ikoner/krystall.svg" alt="" className={confirm.gem}/>
            <svg className={confirm.check} viewBox="-10 -10 120 120">
                <path d="M37 51 l9 9 l18 -20" pathLength={1}/>
            </svg>
        </div>
    );
}

function Done() {
    return (
        <main className={confirm.main}>
            <div className={`${confirm.card} ${styles.card}`}>
                <CheckBadge/>
                <h1 className={confirm.title}>Takk, vi sees!</h1>
                <p className={confirm.muted} role="status">Bedriften ser nå at du kommer.</p>
                <Link href="/min-besti" className={confirm.minBesti}>Se timen i Min BESTI</Link>
                <Link href="/" className={confirm.back}>Tilbake til forsiden</Link>
            </div>
        </main>
    );
}

// "Kommer du?": the page behind the link in the reminder e-mail. The link only shows the question; the yes is
// a button, so a mail program that opens links on its own cannot answer for the customer
export default async function AttendancePage({ searchParams }: AttendancePageProps) {
    const { token, svar } = await searchParams;
    if (svar === "ja") {
        return <Done/>;
    }

    const visit = svar || !token ? null : await getAttendance(token);
    if (!visit) {
        return (
            <main className={confirm.main}>
                <div className={`${confirm.card} ${styles.card}`}>
                    <h1 className={confirm.title}>Lenken er ikke gyldig lenger</h1>
                    <p className={confirm.muted} role="status">
                        Kanskje timen er flyttet, avlyst eller allerede begynt. Timene dine står alltid i Min BESTI.
                    </p>
                    <Link href="/min-besti" className={confirm.minBesti}>Se timene dine i Min BESTI</Link>
                    <Link href="/" className={confirm.back}>Tilbake til forsiden</Link>
                </div>
            </main>
        );
    }
    if (visit.confirmed) {
        return <Done/>;
    }

    return (
        <main className={confirm.main}>
            <div className={`${confirm.card} ${styles.card}`}>
                <h1 className={confirm.title}>Kommer du?</h1>
                <p className={styles.info}>
                    Si fra med ett trykk, så vet {visit.businessName} at tiden er din.
                </p>
                <div className={styles.swap}>
                    <p className={styles.new}>
                        <span className={styles.label}>Timen din</span>
                        <span className={styles.newDate}>{formatDate(visit.startUtc)}</span>
                        <span className={styles.newTime}>kl. {formatTime(visit.startUtc)}</span>
                    </p>
                </div>

                <dl className={confirm.details}>
                    <dt>Bedrift</dt>
                    <dd>{visit.businessName}</dd>
                    <dt>Tjeneste</dt>
                    <dd><CrystalIcon name="stjerne"/> {visit.serviceName}</dd>
                    <dt>Hos</dt>
                    <dd>{visit.employeeName}</dd>
                </dl>

                <form action={confirmAttendanceAction}>
                    <input type="hidden" name="token" value={token}/>
                    <SubmitButton className={`${confirm.minBesti} ${styles.yes}`} pendingText="Lagrer…">Ja, jeg kommer</SubmitButton>
                </form>
                <p className={styles.note}>
                    Kan du ikke komme? Avbestill i <Link href="/min-besti">Min BESTI</Link> eller{" "}
                    <a href={`tel:${visit.businessPhone.replace(/\s/g, "")}`}>ring {visit.businessName} på {visit.businessPhone}</a>,
                    så kan noen andre få tiden.
                </p>
            </div>
        </main>
    );
}
