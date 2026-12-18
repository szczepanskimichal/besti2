import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { getMe, getMyBookings, getMyInvites, getMyRebookReminders, getMyWaitlist, getUnreadMessages } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatDay, formatTime, isIsoDate, osloDay, sameDay, shiftDay, todayInOslo } from "@/lib/format";
import { bookingsToReview, upcomingBookings } from "@/lib/minBesti";
import { canCancelOnline } from "@/lib/freeCancel";
import type { CustomerBooking, RebookReminder } from "@/lib/types";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import { answerMyNewTimeAction, cancelMySeriesAction, confirmMyAttendanceAction, leaveWaitlistAction, removeRebookReminderAction, shareInviteAgainAction } from "./actions";
import { withdrawInviteAction } from "../invitasjon/actions";
import CancelBookingForm from "./CancelBookingForm";
import Countdown, { FreeCancelLeft } from "./Countdown";
import MyCalendar, { type CalendarView, type Suggestion } from "./MyCalendar";
import StatusStamp from "./StatusStamp";
import MinBestiTabs from "@/components/MinBestiTabs/MinBestiTabs";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
// Same cards, status colours and buttons as the business panel
import styles from "../panel/page.module.css";
import waitlistStyles from "./waitlist.module.css";
import mine from "./bookings.module.css";
import EmptyState from "@/components/EmptyState/EmptyState";
import PersonsIcon from "@/components/PersonsIcon/PersonsIcon";

export const metadata: Metadata = {
    title: "Min BESTI",
};

type MyBookingsPageProps = {
    searchParams: Promise<{ feil?: string; avbestilt?: string; antall?: string; igjen?: string; svar?: string; invitasjon?: string; visning?: string; dag?: string }>;
};

// Only the coming visits: past and cancelled ones are gone (past visits can still be reviewed for 30 days)
export default async function MyBookingsPage({ searchParams }: MyBookingsPageProps) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/min-besti");
    }
    // Both at the same time instead of one after the other
    const [me, bookings, invites, waitlist, rebook, unread] = await Promise.all([
        getMe(token), getMyBookings(token), getMyInvites(token), getMyWaitlist(token), getMyRebookReminders(token),
        getUnreadMessages(token, "me"),
    ]);
    if (me?.isBusiness) {
        redirect("/panel");
    }
    if (!bookings) {
        redirect("/logg-inn?neste=/min-besti");
    }
    const { feil, avbestilt, antall, igjen, svar, invitasjon, visning, dag } = await searchParams;
    const upcoming = upcomingBookings(bookings);
    // "Fast time": the first coming visit of each series carries "Avbestill hele den faste timen"
    const firstOfSeries = new Set<string>();
    const seenSeries = new Set<string>();
    for (const booking of [...upcoming].sort((a, b) => a.startUtc.localeCompare(b.startUtc))) {
        const key = `${booking.businessId}|${booking.serviceId}|${booking.seriesWeeks}`;
        if (booking.seriesWeeks && !seenSeries.has(key)) {
            seenSeries.add(key);
            firstOfSeries.add(booking.id);
        }
    }
    // Min kalender: all visits that were not cancelled (also the past ones, for "Bestill igjen"), soonest first
    const today = todayInOslo();
    const view: CalendarView = ["ar", "maned", "uke", "dag", "plan"].includes(visning ?? "") ? visning as CalendarView : "maned";
    const calendarDay = isIsoDate(dag) ? dag : today;
    const calendarVisits = bookings.filter((b) => b.status !== "Avlyst")
        .sort((a, b) => a.startUtc.localeCompare(b.startUtc));
    const calendarLink = (to: CalendarView, day: string) =>
        `/min-besti?${new URLSearchParams({ visning: to, dag: day })}`;
    const suggestions = rebookSuggestions(rebook, calendarVisits, today);
    // BESTI sammen: my invitations others can still join, and who each shared visit is with
    const waiting = (invites ?? []).filter((i) => i.open && i.isInviter);
    const together = new Map((invites ?? []).map((i) => [i.id, i]));
    const myFirstName = me?.fullName?.split(" ")[0];
    const others = (names: string[]) => {
        const rest = [...names];
        const mine = rest.indexOf(myFirstName ?? "");
        if (mine >= 0) {
            rest.splice(mine, 1);
        }
        return rest.length <= 1 ? rest.join("") : `${rest.slice(0, -1).join(", ")} og ${rest[rest.length - 1]}`;
    };
    const toReview = bookingsToReview(bookings).length;
    return (
        <main className={`${styles.main} ${mine.page}`}>
            <h1 className={mine.title}>Min BESTI</h1>
            <MinBestiTabs/>
            {feil === "ny-tid" && (
                <p className={styles.error} role="alert">
                    Svaret kunne ikke lagres. Timen kan allerede være endret eller ha startet.
                </p>
            )}
            {feil === "fast-time" && (
                <p className={styles.error} role="alert">Den faste timen kunne ikke avbestilles. Prøv igjen.</p>
            )}
            {feil === "kommer" && (
                <p className={styles.error} role="alert">
                    Svaret kunne ikke lagres. Timen kan allerede være endret eller ha startet.
                </p>
            )}
            {svar === "kommer" && (
                <p className={styles.muted} role="status">Takk! Bedriften ser nå at du kommer.</p>
            )}
            {svar === "godtatt" && (
                <p className={styles.muted} role="status">Takk! Vi har gitt beskjed til bedriften.</p>
            )}
            {svar === "avslatt" && (
                <p className={styles.muted} role="status">Timen er avlyst, og bedriften har fått beskjed.</p>
            )}
            {avbestilt === "fast" ? (
                <p className={styles.muted} role="status">
                    {Number(antall) === 1 ? "1 time" : `${Number(antall) || 0} timer`} i den faste timen er avbestilt.
                    {Number(igjen) > 0 && ` ${igjen} er innenfor fristen for gratis avbestilling og står fortsatt. Ring bedriften hvis du ikke kan komme.`}
                </p>
            ) : avbestilt && <p className={styles.muted} role="status">Bestillingen er avbestilt.</p>}
            {invitasjon === "trukket" && (
                <p className={styles.muted} role="status">Invitasjonen er trukket tilbake. Ingenting ble bestilt.</p>
            )}
            {feil === "invitasjon" && (
                <p className={styles.error} role="alert">Invitasjonen kunne ikke endres. Kanskje noen nettopp svarte?</p>
            )}
            <MyCalendar view={view} day={calendarDay} today={today} visits={calendarVisits} waitlist={waitlist}
                        suggestions={suggestions} link={calendarLink}/>
            {waiting.length > 0 && (
                <>
                    <h2>Venter på svar <PersonsIcon persons={2}/></h2>
                    <ul className={styles.list}>
                        {waiting.map((invite) => (
                            <li key={invite.id} className={styles.card}>
                                <div className={styles.cardHeader}>
                                    <p className={styles.when}>
                                        {formatDate(invite.startUtc)}, {formatTime(invite.startUtc)}
                                    </p>
                                    <span className={styles.status}>
                                        Svar innen {formatTime(invite.expiresUtc)}
                                    </span>
                                </div>
                                <p className={styles.service}>
                                    <CrystalIcon name="stjerne"/> {invite.serviceName} hos <Link href={`/${invite.businessSlug}`}>{invite.businessName}</Link>
                                </p>
                                <p className={styles.muted}>
                                    {invite.joined === 0
                                        ? invite.persons === 2 ? "Ingenting er bestilt før vennen din svarer." : `${invite.persons} plasser. Ingenting er bestilt før noen svarer.`
                                        : `${invite.joined} av ${invite.persons} er med: ${invite.names.join(", ")}.`}
                                </p>
                                <div className={styles.actions}>
                                    <form action={shareInviteAgainAction}>
                                        <input type="hidden" name="inviteId" value={invite.id}/>
                                        <SubmitButton className={styles.primaryButton} pendingText="Lager lenke…">Del igjen</SubmitButton>
                                    </form>
                                    {/* After the first yes the visits are booked: then it just runs until the deadline */}
                                    {invite.status === "Venter" && (
                                        <form action={withdrawInviteAction}>
                                            <input type="hidden" name="inviteId" value={invite.id}/>
                                            <SubmitButton className={styles.dangerButton} pendingText="Trekker tilbake…">Trekk tilbake</SubmitButton>
                                        </form>
                                    )}
                                </div>
                            </li>
                        ))}
                    </ul>
                </>
            )}
            {toReview > 0 && (
                <Link href="/min-besti/vurderinger" className={mine.review}>
                    <CrystalIcon name="stjerne"/>
                    Du har {toReview === 1 ? "1 time" : `${toReview} timer`} du kan vurdere
                </Link>
            )}
            {/* Ada 2026-11-03: Plan ("Alt som kommer") already lists every coming visit, so Kommende is not repeated under it */}
            {view !== "plan" && (
                <>
                    <h2>Kommende</h2>
                    {upcoming.length === 0 ? (
                        <EmptyState icon="sparkles" title="Ingen kommende timer" action={{ href: "/", label: "Finn en bedrift" }}>
                            Når du bestiller, ser du timen her, med nedtelling, veibeskrivelse og avbestilling.
                        </EmptyState>
                    ) : (
                        <ul className={styles.list}>
                            {upcoming.map((booking) => booking.status === "VenterKunde" ? (
                                // The business moved the visit: only the change and the answer, nothing else
                                <li key={booking.id} id={`time-${booking.id}`} className={`${mine.card} ${mine.movedCard}`}>
                                    <MovedVisit booking={booking}/>
                                </li>
                            ) : (
                                <li key={booking.id} id={`time-${booking.id}`} className={mine.card}>
                                    <div className={mine.besideStamp}>
                                        {/* A course over several days: first and last day, the time is the same each day */}
                                        <p className={mine.date}>
                                            {formatDate(booking.startUtc)}
                                            {!sameDay(booking.startUtc, booking.endUtc) && ` – ${formatDate(booking.endUtc)}`}
                                        </p>
                                        <div className={mine.timeRow}>
                                            <span className={mine.time}>{formatTime(booking.startUtc)}–{formatTime(booking.endUtc)}</span>
                                            <Countdown startUtc={booking.startUtc}/>
                                        </div>
                                    </div>
                                    <StatusStamp status={booking.status}/>
                                    <p className={mine.place}>
                                        <Link href={`/${booking.businessSlug}`}>{booking.businessName}</Link>
                                        <br/>
                                        {booking.businessAddress}
                                    </p>
                                    <p className={mine.service}>
                                        <CrystalIcon name="stjerne"/> {booking.serviceName} hos {booking.employeeName}
                                    </p>
                                    {booking.seriesWeeks && (
                                        <p className={styles.muted}>Fast time hver {booking.seriesWeeks}. uke</p>
                                    )}
                                    <AttendanceRow booking={booking}/>
                                    {booking.inviteId && together.has(booking.inviteId) && others(together.get(booking.inviteId)!.names) && (
                                        <p className={styles.muted}>
                                            <PersonsIcon persons={2}/> Sammen med {others(together.get(booking.inviteId)!.names)}
                                        </p>
                                    )}
                                    <p className={mine.links}>
                                        <Link href={`/min-besti/meldinger/${booking.id}`}>
                                            Meldinger{unread.get(booking.id) ? ` (${unread.get(booking.id)} ny${unread.get(booking.id)! > 1 ? "e" : ""})` : ""}
                                        </Link>
                                        <a href={`/min-besti/kalender/${booking.id}`}>Legg til i kalender</a>
                                        <a href={directionsUrl(booking.businessAddress)} target="_blank" rel="noopener noreferrer">
                                            Veibeskrivelse
                                        </a>
                                    </p>
                                    {/* After the business's free-cancel deadline: only by phone */}
                                    {canCancelOnline(booking) ? (
                                        <div className={mine.cancelRow}>
                                            <details className={mine.cancel}>
                                                <summary>Avbestill</summary>
                                                <p>
                                                    Avbestille {booking.serviceName} {formatDate(booking.startUtc)} kl. {formatTime(booking.startUtc)}?
                                                    Tiden blir ledig for andre.
                                                </p>
                                                <CancelBookingForm bookingId={booking.id}/>
                                            </details>
                                            <FreeCancelLeft untilUtc={freeCancelUntil(booking)}/>
                                        </div>
                                    ) : (
                                        <p className={styles.muted}>
                                            Fristen for gratis avbestilling er ute.{" "}
                                            {/* Ada 2026-11-03: on the phone "Ring bedriften" starts its own line */}
                                            <span className={mine.callLine}>
                                                <a href={`tel:${booking.businessPhone.replace(/\s/g, "")}`}>Ring bedriften på {booking.businessPhone}</a>{" "}
                                                hvis du ikke kan komme.
                                            </span>
                                        </p>
                                    )}
                                    {firstOfSeries.has(booking.id) && (
                                        <details className={`${mine.cancel} ${mine.seriesCancel}`}>
                                            <summary>Avbestill hele den faste timen</summary>
                                            <p>
                                                Alle kommende timer hos {booking.businessName} blir avbestilt. Timer
                                                innenfor fristen for gratis avbestilling står fortsatt.
                                            </p>
                                            <form action={cancelMySeriesAction}>
                                                <input type="hidden" name="bookingId" value={booking.id}/>
                                                <SubmitButton className={styles.dangerButton} pendingText="Avbestiller…">
                                                    Ja, avbestill alle
                                                </SubmitButton>
                                            </form>
                                        </details>
                                    )}
                                </li>
                            ))}
                        </ul>
                    )}
                </>
            )}
            {/* Ada 2026-11-03: the venteliste comes after Kommende */}
            {waitlist.length > 0 && (
                <>
                    <h2>Venteliste <CrystalIcon name="bjelle"/></h2>
                    <ul className={styles.list}>
                        {waitlist.map((entry) => {
                            const times = `/${entry.businessSlug}/bestill?${new URLSearchParams({
                                tjeneste: entry.serviceId, maned: entry.date.slice(0, 7), dato: entry.date,
                                ...(entry.employeeId ? { ansatt: entry.employeeId } : {}),
                            })}`;
                            return (
                                <li key={entry.id} className={styles.card}>
                                    <div className={styles.cardHeader}>
                                        <p className={styles.when}>{formatDay(entry.date)}</p>
                                        <span className={`${mine.waitBadge} ${entry.notified ? mine.waitBadgeFree : ""}`}>
                                            <CrystalIcon name="bjelle"/>{entry.notified ? "Det ble ledig!" : "Venter på ledig tid"}
                                        </span>
                                    </div>
                                    <p className={mine.place}>
                                        <Link href={`/${entry.businessSlug}`}>{entry.businessName}</Link>
                                    </p>
                                    <p className={mine.service}>
                                        <CrystalIcon name="stjerne"/> {entry.serviceName}{entry.employeeName && ` hos ${entry.employeeName}`}
                                    </p>
                                    <div className={styles.actions}>
                                        <Link href={times} className={`${styles.primaryButton} ${waitlistStyles.linkButton}`}>Se ledige tider</Link>
                                        <form action={leaveWaitlistAction}>
                                            <input type="hidden" name="id" value={entry.id}/>
                                            <SubmitButton className={styles.secondaryButton} pendingText="Fjerner…">Fjern</SubmitButton>
                                        </form>
                                    </div>
                                </li>
                            );
                        })}
                    </ul>
                </>
            )}
            {rebook.length > 0 && (
                <>
                    <h2>Påminnelser om ny time</h2>
                    <ul className={styles.list}>
                        {rebook.map((reminder) => (
                            <li key={reminder.id} className={styles.card}>
                                <p className={mine.place}>
                                    <Link href={`/${reminder.businessSlug}`}>{reminder.businessName}</Link>
                                </p>
                                <p className={mine.service}>
                                    <CrystalIcon name="stjerne"/> {reminder.serviceName}
                                </p>
                                <p className={styles.muted}>Vi minner deg på det {reminder.weeks} uker etter hver time.</p>
                                <form action={removeRebookReminderAction} className={styles.actions}>
                                    <input type="hidden" name="id" value={reminder.id}/>
                                    <SubmitButton className={styles.secondaryButton} pendingText="Fjerner…">Slå av</SubmitButton>
                                </form>
                            </li>
                        ))}
                    </ul>
                </>
            )}
        </main>
    );
}

// Only a confirmed visit with a deadline (0 = cancel any time, and a waiting one can always be cancelled)
function freeCancelUntil(booking: CustomerBooking): string | null {
    if (booking.status !== "Bekreftet" || booking.freeCancelHours === 0) {
        return null;
    }
    return new Date(new Date(booking.startUtc).getTime() - booking.freeCancelHours * 60 * 60 * 1000).toISOString();
}

// Google Maps route from where you are (opens the Maps app on the phone). Free, no API key
function directionsUrl(address: string): string {
    return `https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(address)}`;
}

// "Tid for ny time?" in the calendar: the last visit of the service + the reminder's weeks (today at the earliest),
// unless a new visit of that service is already booked
function rebookSuggestions(reminders: RebookReminder[], visits: CustomerBooking[], today: string): Suggestion[] {
    const nowUtc = new Date().toISOString();
    return reminders.flatMap((reminder) => {
        const same = visits.filter((b) => b.serviceId === reminder.serviceId && b.status !== "MotteIkke");
        const last = same.filter((b) => b.endUtc < nowUtc).at(-1);
        if (!last || same.some((b) => b.startUtc > nowUtc)) {
            return [];
        }
        const due = shiftDay(osloDay(last.startUtc), reminder.weeks * 7);
        const date = due < today ? today : due;
        const query = new URLSearchParams({ tjeneste: reminder.serviceId, maned: date.slice(0, 7), dato: date });
        if (reminder.employeeId) {
            query.set("ansatt", reminder.employeeId);
        }
        return [{
            date,
            serviceName: reminder.serviceName,
            businessName: reminder.businessName,
            businessSlug: reminder.businessSlug,
            bookHref: `/${reminder.businessSlug}/bestill?${query}`,
        }];
    });
}

// "Bekreft at du kommer": the question from the reminder the day before, answered with one tap; afterwards a
// small mint check, so the customer sees the business knows
function AttendanceRow({ booking }: { booking: CustomerBooking }) {
    if (booking.status !== "Bekreftet") {
        return null;
    }
    if (booking.attendance === "Kommer") {
        return <p className={mine.attending}><CrystalIcon name="tommel"/> Du har sagt at du kommer</p>;
    }
    if (booking.attendance !== "Spurt") {
        return null;
    }
    return (
        <form action={confirmMyAttendanceAction} className={mine.attendAsk}>
            <input type="hidden" name="bookingId" value={booking.id}/>
            <span>Kommer du?</span>
            <SubmitButton className={mine.movedYes} pendingText="Lagrer…">Ja, jeg kommer</SubmitButton>
        </form>
    );
}

// A visit the business moved: the change in short and the two answers. The rest of the card
// (countdown, address, calendar, Avbestill) comes back once the customer has answered
function MovedVisit({ booking }: { booking: CustomerBooking }) {
    const before = booking.previousStartUtc;
    const same = !!before && sameDay(before, booking.startUtc);
    return (
        <>
            <StatusStamp status={booking.status}/>
            <div className={mine.besideStamp}>
                <p className={mine.movedTitle}>
                    <Link href={`/${booking.businessSlug}`} className={mine.movedBusiness}>{booking.businessName}</Link> vil flytte timen
                </p>
                <p className={mine.service}>
                    <CrystalIcon name="stjerne"/> {booking.serviceName} hos {booking.employeeName}
                </p>
            </div>
            <div className={mine.movedTimes}>
                {same && <p className={mine.movedDay}>{formatDate(booking.startUtc)}</p>}
                {before && (
                    <p className={mine.movedOld}>
                        Før <s>{same ? "" : `${formatDate(before)} `}kl. {formatTime(before)}</s>
                    </p>
                )}
                <p className={mine.movedNew}>
                    <span>Ny tid</span> {same ? "" : `${formatDate(booking.startUtc)} `}kl. {formatTime(booking.startUtc)}
                </p>
            </div>
            <div className={mine.movedActions}>
                <form action={answerMyNewTimeAction}>
                    <input type="hidden" name="bookingId" value={booking.id}/>
                    <input type="hidden" name="svar" value="ja"/>
                    <SubmitButton className={mine.movedYes} pendingText="Lagrer…">Ja, det passer</SubmitButton>
                </form>
                <form action={answerMyNewTimeAction}>
                    <input type="hidden" name="bookingId" value={booking.id}/>
                    <input type="hidden" name="svar" value="nei"/>
                    <SubmitButton className={mine.movedNo} pendingText="Lagrer…">Passer ikke</SubmitButton>
                </form>
            </div>
        </>
    );
}

