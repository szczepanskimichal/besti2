import type { Metadata } from "next";
import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { getPanelBusiness, getPanelCourseDates } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatCourseDate, osloDay, todayInOslo } from "@/lib/format";
import { statusLabels } from "@/lib/bookingStatus";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import PanelNav from "../../../PanelNav";
import panel from "../../../page.module.css";
import styles from "../../tjenester.module.css";
import CourseDateForm from "./CourseDateForm";
import { deleteCourseDateAction } from "./actions";
import { confirmBookingAction } from "../../../actions";
import kurs from "./kurs.module.css";

export const metadata: Metadata = { title: "Kursdatoer" };

type CoursePageProps = {
    params: Promise<{ id: string }>;
    searchParams: Promise<{ "lagt-til"?: string; slettet?: string; feil?: string }>;
};

// Kurs: the business adds course dates and sees who has a place on each
export default async function CoursePage({ params, searchParams }: CoursePageProps) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }
    const { id } = await params;
    const query = await searchParams;
    const [business, dates] = await Promise.all([getPanelBusiness(token), getPanelCourseDates(token, id)]);
    if (!business) {
        redirect("/logg-inn");
    }
    const service = business.services.find((s) => s.id === id);
    if (!service || !dates) {
        notFound();
    }
    const places = service.maxParticipants ?? 1;
    const fromMinutes = 10 * 60 + Math.min(service.durationMinutes, 13 * 60);
    const defaultTo = `${String(Math.floor(fromMinutes / 60)).padStart(2, "0")}:${String(fromMinutes % 60).padStart(2, "0")}`;

    return (
        <main className={panel.main}>
            <PanelNav title="Kursdatoer" active="Tjenester"/>
            <p className={kurs.back}><Link href="/panel/tjenester">← Tjenester</Link></p>
            <h2 className={kurs.title}>{service.name}</h2>
            <p className={kurs.lead}>
                {places > 1
                    ? `Maks ${places} deltakere per kursdato. Kundene ser datoene og bestiller plass selv.`
                    : "Sett «Maks deltakere» til mer enn 1 under Rediger for å gjøre tjenesten til et kurs."}
            </p>

            {query["lagt-til"] && <p className={kurs.notice} role="status">Kursdatoen er lagt til.</p>}
            {query.slettet && <p className={kurs.notice} role="status">Kursdatoen er slettet.</p>}
            {query.feil && query.feil !== "slett" && (
                <p className={styles.error} role="alert">Det gikk ikke. Prøv igjen.</p>
            )}
            {query.feil === "slett" && (
                <p className={styles.error} role="alert">
                    Noen har plass på denne datoen. Avlys plassene deres i kalenderen først.
                </p>
            )}

            {dates.length === 0 ? (
                <p className={kurs.empty}>Ingen kursdatoer ennå. Legg til den første under.</p>
            ) : (
                <ul className={kurs.dates}>
                    {dates.map((date) => {
                        const taken = date.participants.length;
                        return (
                            <li key={date.id} className={kurs.date}>
                                <div className={kurs.dateHead}>
                                    <div>
                                        <p className={kurs.when}>
                                            <CrystalIcon name="stjerne"/> {formatCourseDate(date.startUtc, date.endUtc)}
                                        </p>
                                        <p className={kurs.who}>Hos {date.employeeName}</p>
                                    </div>
                                    <span className={taken >= date.capacity ? kurs.full : kurs.count}>
                                        {taken} av {date.capacity} plasser tatt
                                    </span>
                                </div>
                                {taken > 0 ? (
                                    <ol className={kurs.people}>
                                        {date.participants.map((p) => (
                                            <li key={p.bookingId}>
                                                <Link href={`/panel?dag=${osloDay(date.startUtc)}&bestilling=${p.bookingId}`}>
                                                    {p.name}
                                                </Link>
                                                <a href={`tel:${p.phone}`}>{p.phone}</a>
                                                {p.email && <a href={`mailto:${p.email}`}>{p.email}</a>}
                                                <span className={p.status === "Venter" ? kurs.waiting : kurs.ok}>
                                                    {statusLabels[p.status as keyof typeof statusLabels] ?? p.status}
                                                </span>
                                                {p.status === "Venter" && (
                                                    <form action={confirmBookingAction}>
                                                        <input type="hidden" name="bookingId" value={p.bookingId}/>
                                                        <input type="hidden" name="tilbake" value={`/panel/tjenester/${service.id}/kurs`}/>
                                                        <SubmitButton className={kurs.confirm} pendingText="Bekrefter…">Bekreft</SubmitButton>
                                                    </form>
                                                )}
                                                {p.note && <span className={kurs.note}>«{p.note}»</span>}
                                            </li>
                                        ))}
                                    </ol>
                                ) : (
                                    <form action={deleteCourseDateAction} className={kurs.delete}>
                                        <input type="hidden" name="serviceId" value={service.id}/>
                                        <input type="hidden" name="courseDateId" value={date.id}/>
                                        <span>Ingen påmeldte ennå.</span>
                                        <SubmitButton className={styles.dangerButton} pendingText="Sletter…">
                                            Slett datoen
                                        </SubmitButton>
                                    </form>
                                )}
                            </li>
                        );
                    })}
                </ul>
            )}

            {places > 1 && (
                <section className={`${styles.sheet} ${styles.editSheet}`}>
                    <h3 className={kurs.formTitle}>Legg til kursdato</h3>
                    <CourseDateForm serviceId={service.id} defaultTo={defaultTo} minDate={todayInOslo()}
                                    employees={business.employees.map((e) => ({ id: e.id, name: `${e.name} ${e.lastName}` }))}/>
                </section>
            )}
        </main>
    );
}
