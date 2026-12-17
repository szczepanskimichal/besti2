import Link from "next/link";
import { formatDay, formatTime, mapsLink, osloDay } from "@/lib/format";
import { statusLabels } from "@/lib/bookingStatus";
import type { PanelBooking } from "@/lib/types";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { cancelBookingAction, confirmBookingAction, confirmGroupAction } from "../actions";
import { NoShowButtons, NoShowCount } from "../NoShow";
import GroupSummary from "./GroupSummary";
import AttendanceNote from "./AttendanceNote";
import styles from "../page.module.css";
import calendar from "../calendar.module.css";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";

// The details window for one visit: customer, contact, note and Bekreft / Avlys
// members = all visits of the same BESTI sammen group (same time, other employees), each with its link
// unread = messages from the customer nobody has read yet ("Meldinger")
export default function BookingDetails({ booking, members = [], closeHref, moveHref, unread = 0 }: {
    booking: PanelBooking; members?: { booking: PanelBooking; href: string }[]; closeHref: string; moveHref: string;
    unread?: number;
}) {
    const { started, canConfirm, canCancel, canMove } = allowedActions(booking);
    // BESTI sammen: everyone in the group still waiting (this visit included), confirmed with one click
    const waiting = booking.group ? members.filter((m) => allowedActions(m.booking).canConfirm).map((m) => m.booking) : [];
    const confirmAll = waiting.some((b) => b.id !== booking.id);
    return (
        <div className={calendar.overlay}>
            <section className={calendar.dialog} role="dialog" aria-modal="true" aria-labelledby="booking-title">
                <div className={calendar.dialogHead}>
                    <h2 id="booking-title" className={calendar.dialogTitle}>{booking.customerName}</h2>
                    <Link href={closeHref} scroll={false} className={calendar.close} aria-label="Lukk">✕</Link>
                </div>
                <p className={calendar.dialogWhen}>
                    {formatDay(osloDay(booking.startUtc))}, {formatTime(booking.startUtc)}–{formatTime(booking.endUtc)}
                </p>
                <span className={`${styles.status} ${styles[booking.status] ?? ""}`}>
                    {statusLabels[booking.status] ?? booking.status}
                </span>
                <p className={styles.service}><CrystalIcon name="stjerne"/> {booking.serviceName} hos {booking.employeeName}</p>
                <AttendanceNote booking={booking}/>
                {booking.group && <GroupSummary group={booking.group} members={members} current={booking.id}/>}
                {booking.previousStartUtc && (
                    <p className={styles.muted}>
                        Flyttet fra {formatDay(osloDay(booking.previousStartUtc))} kl. {formatTime(booking.previousStartUtc)}.
                        Kunden har fått en lenke for å godta den nye tiden.
                    </p>
                )}
                <p className={styles.customer}>
                    <a href={`tel:${booking.customerPhone}`}>{booking.customerPhone}</a>
                    {booking.customerEmail && (
                        <>
                            {" · "}
                            <a href={`mailto:${booking.customerEmail}`}>{booking.customerEmail}</a>
                        </>
                    )}
                </p>
                {booking.canMessage && (
                    <p>
                        <Link href={`/panel/meldinger/${booking.id}`} className={`${unread ? styles.primaryButton : styles.secondaryButton} ${calendar.messagesButton}`}>
                            <CrystalIcon name="snakkeboble"/> Meldinger{unread ? ` (${unread} ny${unread > 1 ? "e" : ""})` : ""}
                        </Link>
                    </p>
                )}
                <NoShowCount count={booking.noShowCount}/>
                {booking.salonNote && (
                    <p className={styles.salonNote}><CrystalIcon name="notatblokk"/> {booking.salonNote}</p>
                )}
                {booking.customerKey && (
                    <p>
                        <Link href={`/panel/kunder/${encodeURIComponent(booking.customerKey)}`}>
                            {booking.salonNote ? "Kundekort" : "Kundekort og notat"} →
                        </Link>
                    </p>
                )}
                {booking.visitAddress && (
                    <p>
                        <CrystalIcon name="pinne"/>{" "}
                        <a href={mapsLink(booking.visitAddress)} target="_blank" rel="noopener noreferrer">{booking.visitAddress}</a>
                    </p>
                )}
                {booking.customerNote && (
                    <div className={styles.note}>
                        <p><CrystalIcon name="snakkeboble"/> {booking.customerNote}</p>
                        {booking.customerEmail && (
                            <a href={`mailto:${booking.customerEmail}?subject=${encodeURIComponent("Svar på bestillingen din")}`}>
                                Svar på e-post
                            </a>
                        )}
                    </div>
                )}
                {(canConfirm || canCancel || confirmAll) && (
                    <div className={styles.actions}>
                        {confirmAll && (
                            <form action={confirmGroupAction}>
                                {waiting.map((b) => <input key={b.id} type="hidden" name="bookingId" value={b.id}/>)}
                                <input type="hidden" name="tilbake" value={closeHref}/>
                                <SubmitButton className={styles.primaryButton} pendingText="Bekrefter…">
                                    {canConfirm ? `Bekreft alle ${waiting.length}` : `Bekreft resten av gruppa (${waiting.length})`}
                                </SubmitButton>
                            </form>
                        )}
                        {canConfirm && (
                            <form action={confirmBookingAction}>
                                <input type="hidden" name="bookingId" value={booking.id}/>
                                <input type="hidden" name="tilbake" value={closeHref}/>
                                <SubmitButton className={confirmAll ? styles.secondaryButton : styles.primaryButton}
                                              pendingText="Bekrefter…">
                                    {confirmAll ? `Bare ${booking.customerName.split(" ")[0]}` : "Bekreft"}
                                </SubmitButton>
                            </form>
                        )}
                        {canMove && (
                            <Link href={moveHref} scroll={false} className={styles.secondaryButton}>Flytt</Link>
                        )}
                        {canCancel && (
                            <details>
                                <summary className={styles.dangerButton}>Avlys</summary>
                                <p>Er du sikker?{booking.customerEmail && " Kunden får beskjed på e-post."}</p>
                                <form action={cancelBookingAction}>
                                    <input type="hidden" name="bookingId" value={booking.id}/>
                                    <input type="hidden" name="tilbake" value={closeHref}/>
                                    {booking.customerEmail && (
                                        <label className={styles.cancelMessage}>
                                            Melding til kunden (valgfritt)
                                            <textarea name="melding" maxLength={300} rows={2}
                                                      placeholder="F.eks. Beklager, Ingrid er syk."/>
                                        </label>
                                    )}
                                    <SubmitButton className={styles.dangerButton} pendingText="Avlyser…">Ja, avlys</SubmitButton>
                                </form>
                            </details>
                        )}
                    </div>
                )}
                {/* "Fast time": make it repeat, or see and stop the series */}
                {(booking.seriesWeeks || (canMove && !booking.group)) && (
                    <p>
                        <Link href={`/panel/fast-time/${booking.id}?${new URLSearchParams({ dag: osloDay(booking.startUtc) })}`}>
                            {booking.seriesWeeks ? `Fast time hver ${booking.seriesWeeks}. uke →` : "Gjør til fast time →"}
                        </Link>
                    </p>
                )}
                {started && <NoShowButtons booking={booking} back={closeHref}/>}
            </section>
        </div>
    );
}

// Bekreft while waiting; Avlys and Flytt only before the visit starts (the API refuses them afterwards)
export function allowedActions(booking: PanelBooking) {
    const started = new Date(booking.startUtc).getTime() <= Date.now();
    const open = booking.status !== "Avlyst" && !started;
    return {
        started,
        // After the start time "Møtte" / "Møtte ikke" take over from "Bekreft"
        canConfirm: booking.status === "Venter" && !started,
        canCancel: open,
        canMove: open && !booking.courseDateId, // a place on a kurs is not moved: the customer picks another date
    };
}
