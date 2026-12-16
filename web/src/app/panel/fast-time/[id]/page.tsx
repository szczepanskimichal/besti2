import type { Metadata } from "next";
import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { getPanelBookings } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatTime, osloDay } from "@/lib/format";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import SeriesForm from "./SeriesForm";
import { stopSeriesAction } from "./actions";
import panel from "../../page.module.css";
import styles from "./page.module.css";

export const metadata: Metadata = { title: "Fast time" };

type Props = {
    params: Promise<{ id: string }>;
    searchParams: Promise<{ dag?: string; laget?: string; kolliderer?: string; avsluttet?: string }>;
};

// "Fast time": the same service, employee, weekday and time every few weeks, up to half a year ahead
export default async function SeriesPage({ params, searchParams }: Props) {
    const { id } = await params;
    const { dag, laget, kolliderer, avsluttet } = await searchParams;
    const token = await getToken();
    if (!token) {
        redirect(`/logg-inn?neste=/panel`);
    }
    if (!dag || !/^\d{4}-\d{2}-\d{2}$/.test(dag)) {
        notFound();
    }
    const bookings = await getPanelBookings(token, dag, dag);
    const booking = bookings?.find((b) => b.id === id);
    if (!booking) {
        notFound();
    }
    const visit = `/panel?${new URLSearchParams({ dag: osloDay(booking.startUtc), bestilling: booking.id })}`;
    // Times that were taken: each with a link to its day in the calendar, to fix by hand
    const conflicts = (kolliderer ?? "").split(",").filter((t) => !Number.isNaN(Date.parse(t))).slice(0, 30);
    const made = Number(laget ?? -1);

    return (
        <main className={`${panel.main} ${styles.main}`}>
            <Link href={visit} className={styles.back}>← Til timen</Link>
            <h1 className={panel.title}>Fast time</h1>
            <p className={styles.about}>
                <span className={styles.customer}>{booking.customerName}</span>
                <br/>
                <CrystalIcon name="stjerne"/> {booking.serviceName} hos {booking.employeeName},{" "}
                {formatDate(booking.startUtc)} kl. {formatTime(booking.startUtc)}
            </p>

            {made >= 0 && (
                <p className={styles.success} role="status">
                    {made === 0 ? "Ingen nye timer ble laget." : `${made} nye timer er lagt inn og bekreftet.`}
                    {booking.customerEmail && made > 0 && " Kunden har fått én e-post med alle tidene."}
                </p>
            )}
            {conflicts.length > 0 && (
                <section className={styles.conflicts}>
                    <h2 className={styles.heading}>Disse tidene var opptatt</h2>
                    <p className={styles.small}>Finn en annen tid med kunden og legg dem inn selv.</p>
                    <ul>
                        {conflicts.map((time) => (
                            <li key={time}>
                                <Link href={`/panel?${new URLSearchParams({ dag: osloDay(time) })}`}>
                                    {formatDate(time)} kl. {formatTime(time)}
                                </Link>
                            </li>
                        ))}
                    </ul>
                </section>
            )}
            {avsluttet && (
                <p className={avsluttet === "feil" ? styles.error : styles.success} role="status">
                    {avsluttet === "feil"
                        ? "Kunne ikke avslutte den faste timen. Prøv igjen."
                        : `Den faste timen er avsluttet. ${avsluttet} kommende timer er avlyst, og kunden har fått beskjed.`}
                </p>
            )}

            {booking.seriesWeeks ? (
                <section className={styles.card}>
                    <h2 className={styles.heading}>Hver {booking.seriesWeeks}. uke</h2>
                    <p className={styles.small}>
                        Hver time kan flyttes eller avlyses for seg i kalenderen. Vil du stoppe den faste timen, avlyses
                        alle kommende timer etter denne.
                    </p>
                    <details>
                        <summary className={styles.danger}>Avslutt fast time</summary>
                        <p className={styles.small}>Er du sikker? Kunden får beskjed.</p>
                        <form action={stopSeriesAction}>
                            <input type="hidden" name="bookingId" value={booking.id}/>
                            <input type="hidden" name="dag" value={dag}/>
                            <SubmitButton className={styles.danger} pendingText="Avslutter…">Ja, avslutt</SubmitButton>
                        </form>
                    </details>
                </section>
            ) : (
                <section className={styles.card}>
                    <p className={styles.small}>
                        Samme tjeneste, ansatt, ukedag og klokkeslett, et halvt år fram. Timene blir bekreftet med en
                        gang, og kunden får påminnelse før hver av dem. Er en tid opptatt, hopper vi over den og viser
                        den her.
                    </p>
                    <SeriesForm bookingId={booking.id} day={dag}/>
                </section>
            )}
        </main>
    );
}
