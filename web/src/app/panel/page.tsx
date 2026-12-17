import { cookies } from "next/headers";
import Link from "next/link";
import { redirect } from "next/navigation";
import { getPanelBookingCounts, getPanelBookings, getPanelBusiness, getPanelTimeOff, getUnreadMessages } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDay, formatTime, isIsoDate, osloDay, shiftDay, todayInOslo, weekdayOf } from "@/lib/format";
import MoveBookingForm from "./MoveBookingForm";
import NewBookingForm from "./NewBookingForm";
import PanelNav from "./PanelNav";
import TimeOffForm from "./TimeOffForm";
import FirstSteps from "./FirstSteps";
import { FIRST_STEPS_COOKIE, HOURS_CHECKED_COOKIE, WELCOME_COOKIE } from "./firstStepsCookie";
import BusinessWelcome from "./BusinessWelcome";
import styles from "./page.module.css";
import calendar from "./calendar.module.css";
import { employeeColumns, dayColumns, blocksOn, visibleRange, clock } from "./calendar/calendarLayout";
import { shortDay, weekDays, mondayOf, lastDayOfMonth, shiftMonth, monthTitle, isoWeek } from "./calendar/calendarDates";
import TimeGrid from "./calendar/TimeGrid";
import MonthGrid from "./calendar/MonthGrid";
import YearGrid from "./calendar/YearGrid";
import PhoneList from "./calendar/PhoneList";
import BookingDetails, { allowedActions } from "./calendar/BookingDetails";
import { GroupStrip } from "./calendar/GroupSummary";
import { courseBlocks } from "./calendar/courseBlocks";
import type { PanelBooking } from "@/lib/types";
import CalendarLegend from "./calendar/CalendarLegend";
import PauseDetails from "./calendar/PauseDetails";
import TimeOffDetails from "./calendar/TimeOffDetails";
import DaySummary from "./calendar/DaySummary";
import DateJump from "./calendar/DateJump";
import GlassSelect from "@/components/GlassSelect/GlassSelect";
import type { Metadata } from "next";

export const metadata: Metadata = { title: "Kalender" };

// "Plan": the next two weeks as one list
const PLAN_DAYS = 14;

type CalendarPageProps = {
    searchParams: Promise<{
        dag?: string; visning?: string; ansatt?: string; bestilling?: string; flytt?: string; feil?: string;
        ny?: string; tid?: string; for?: string; blokker?: string; blokkering?: string; varsel?: string; pause?: string;
    }>;
};

// The business calendar: one day with a column per employee, one week with a column per day, a month,
// a whole year as a heat map, or a plan of the next two weeks as a list
export default async function CalendarPage({ searchParams }: CalendarPageProps) {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }

    const query = await searchParams;
    const day = isIsoDate(query.dag) ? query.dag : todayInOslo();
    const week = query.visning === "uke";
    const month = query.visning === "maned";
    const year = query.visning === "ar";
    const plan = query.visning === "plan";
    const view = week ? "uke" : month ? "maned" : year ? "ar" : plan ? "plan" : undefined;
    // Week = Monday to Sunday around the chosen day; month = whole weeks from the 1st to the last day;
    // plan = two weeks from the chosen day; year = only the counts per day (the visits of the day itself are fetched)
    const monthStart = `${day.slice(0, 7)}-01`;
    const first = week ? mondayOf(day) : month ? mondayOf(monthStart) : day;
    const last = week ? shiftDay(first, 6) : month ? shiftDay(mondayOf(lastDayOfMonth(day)), 6)
        : plan ? shiftDay(day, PLAN_DAYS - 1) : day;
    const employeeAsked = view ? query.ansatt : undefined;

    const [business, allBookings, allBlocks, counts] = await Promise.all([
        getPanelBusiness(token), getPanelBookings(token, first, last), getPanelTimeOff(token, first, last),
        year ? getPanelBookingCounts(token, day.slice(0, 4), employeeAsked) : [],
    ]);
    if (!business || !allBookings || !allBlocks) {
        redirect("/logg-inn");
    }
    const jar = await cookies();
    // A brand new business (no services yet) is welcomed once before the calendar
    if (business.services.length === 0 && !jar.has(WELCOME_COOKIE)) {
        return <BusinessWelcome name={business.name} waiting={business.isHidden}/>;
    }

    const employeeFilter = view && business.employees.some((e) => e.id === employeeAsked) ? employeeAsked : undefined;
    const bookings = courseBlocks(allBookings
        // Cancelled visits are gone from the calendar (a link from a notification can still open one)
        .filter((b) => b.status !== "Avlyst")
        .filter((b) => !employeeFilter || b.employeeId === employeeFilter), first, last);
    // Week or month view with one employee: that employee's blocks and the closed days of the whole business
    const blocks = allBlocks.filter((t) => !employeeFilter || !t.employeeId || t.employeeId === employeeFilter);
    const columns = view ? dayColumns(first, last, bookings, blocks) : employeeColumns(business, bookings, blocks, day);
    const range = visibleRange(business, week ? weekDays(first) : [day], bookings);

    // The same view with one value changed (keeps the other choices)
    const link = (change: Record<string, string | undefined>) => {
        const params = new URLSearchParams();
        const values = { dag: day, visning: view, ansatt: employeeFilter, ...change };
        for (const [key, value] of Object.entries(values)) {
            if (value) params.set(key, value);
        }
        return `/panel?${params}`;
    };
    // Kurs: the block opens the course page with all the participants
    const hrefFor = (booking: PanelBooking) => booking.courseDateId && booking.serviceId
        ? `/panel/tjenester/${booking.serviceId}/kurs`
        : link({ bestilling: booking.id });
    const step = week ? 7 : plan ? PLAN_DAYS : 1;
    const previous = year ? `${Number(day.slice(0, 4)) - 1}${day.slice(4)}` : month ? shiftMonth(day, -1) : shiftDay(day, -step);
    const next = year ? `${Number(day.slice(0, 4)) + 1}${day.slice(4)}` : month ? shiftMonth(day, 1) : shiftDay(day, step);
    const unit = year ? "år" : month ? "måned" : week ? "uke" : plan ? "periode" : "dag";
    // The visit opened in the details window (also a cancelled one, even when those are hidden)
    const selected = allBookings.find((b) => b.id === query.bestilling);
    // "Meldinger (2 nye)" in the details window
    const unread = selected?.canMessage ? (await getUnreadMessages(token, "panel")).get(selected.id) ?? 0 : 0;
    const moving = allBookings.find((b) => b.id === query.flytt && allowedActions(b).canMove);
    // BESTI sammen: every visit of the same group, shown and linked in the details window
    const members = selected?.inviteId
        ? allBookings.filter((b) => b.inviteId === selected.inviteId && b.status !== "Avlyst")
            .map((b) => ({ booking: b, href: link({ bestilling: b.id }) }))
        : [];
    const here = link({}); // this view without the details window
    // "+ Ny bestilling", or a click on an empty place in the grid (time and employee filled in)
    const newBooking = query.ny === "1";
    const newTime = query.tid && /^\d{2}:\d{2}$/.test(query.tid) ? query.tid : "09:00";
    const newEmployee = business.employees.some((e) => e.id === query.for) ? query.for : undefined;
    const newTimeOff = query.blokker === "1";
    // A click on "Pause" (day view: ?pause=<employee id>, week view: ?pause=1 on that day)
    const pauseHours = business.openingHours.find((h) => h.dayOfWeek === weekdayOf(day) && h.breakStart && h.breakEnd);
    const pauseEmployee = business.employees.find((e) => e.id === query.pause);
    const pause = query.pause && pauseHours ? {
        day,
        start: pauseHours.breakStart!.slice(0, 5),
        hours: `${pauseHours.breakStart!.slice(0, 5)}–${pauseHours.breakEnd!.slice(0, 5)}`,
        employeeId: pauseEmployee?.id,
        who: pauseEmployee ? `${pauseEmployee.name}${pauseEmployee.lastName ? ` ${pauseEmployee.lastName}` : ""}` : "Hele bedriften",
    } : undefined;
    const selectedBlock = allBlocks.find((t) => t.id === query.blokkering);
    // Visits already in a time that was just blocked (they are kept)
    const overlapping = Number(query.varsel);
    const firstStepsHidden = jar.has(FIRST_STEPS_COOKIE);

    return (
        <main className={`${styles.main} ${calendar.wide}`}>
            <PanelNav title="Kalender"/>
            {business.suspendedReason ? (
                <p className={styles.error} role="status">
                    BESTI har stengt siden midlertidig: {business.suspendedReason}. Kundene finner den ikke og kan
                    ikke bestille nye timer, men timene som allerede er bestilt gjelder. Spørsmål? Skriv til post@bestiapp.no.
                </p>
            ) : business.isHidden && (
                <p className={calendar.notice} role="status">
                    Bedriften venter på godkjenning – vanligvis innen én arbeidsdag. Du kan allerede legge inn
                    tjenester, ansatte og åpningstider. Kundene ser bedriften når den er godkjent.
                </p>
            )}
            {!firstStepsHidden && <FirstSteps business={business} hoursChecked={jar.has(HOURS_CHECKED_COOKIE)}/>}
            {query.feil && (
                <p className={styles.error} role="alert">
                    {query.feil === "for-sent"
                        ? "Bestillingen kan ikke avlyses lenger – timen har allerede startet."
                        : "Kunne ikke endre bestillingen. Prøv igjen."}
                </p>
            )}
            {Number.isInteger(overlapping) && overlapping > 0 && (
                <p className={calendar.notice} role="status">
                    Tiden er blokkert, men det finnes allerede {overlapping === 1 ? "1 bestilling" : `${overlapping} bestillinger`} i
                    perioden. De er ikke avlyst – åpne dem i kalenderen hvis kunden må få beskjed.
                </p>
            )}

            <div className={calendar.controlBar}>
                <div className={calendar.dateGroup}>
                    <div className={calendar.dayNav}>
                        <Link href={link({ dag: previous })} className={calendar.arrow} aria-label={`Forrige ${unit}`}>←</Link>
                        <DateJump day={day} view={view} employee={employeeFilter}>
                            <span className={calendar.dayTitle} role="heading" aria-level={2}>
                                {year ? day.slice(0, 4) : plan ? `${shortDay(first)} – ${shortDay(last)}` : month ? monthTitle(day)
                                    : week ? `Uke ${isoWeek(first)} · ${shortDay(first)} – ${shortDay(last)}` : formatDay(day)}
                            </span>
                        </DateJump>
                        <Link href={link({ dag: next })} className={calendar.arrow} aria-label={`Neste ${unit}`}>→</Link>
                    </div>
                    {day !== todayInOslo() && <Link href={link({ dag: todayInOslo() })} className={calendar.todayLink}>I dag</Link>}
                </div>
                <div className={calendar.segmented} role="group" aria-label="Visning">
                    <Link href={link({ visning: "ar" })} aria-current={year ? "page" : undefined}>År</Link>
                    <Link href={link({ visning: "maned" })} aria-current={month ? "page" : undefined}>Måned</Link>
                    <Link href={link({ visning: "uke" })} aria-current={week ? "page" : undefined}>Uke</Link>
                    <Link href={link({ visning: undefined, ansatt: undefined })} aria-current={view ? undefined : "page"}>Dag</Link>
                    <Link href={link({ visning: "plan" })} aria-current={plan ? "page" : undefined}>Plan</Link>
                </div>
                <div className={calendar.actions}>
                    <Link href={link({ blokker: "1" })} scroll={false} className={calendar.blockButton}>Blokker tid</Link>
                    <Link href={link({ ny: "1" })} scroll={false} className={styles.primaryButton}>+ Ny bestilling</Link>
                </div>
            </div>

            {view && (
                <div className={calendar.filters}>
                    <form method="get" className={calendar.employeeFilter}>
                        <input type="hidden" name="visning" value={view}/>
                        <input type="hidden" name="dag" value={day}/>
                        <label>
                            Ansatt{" "}
                            <GlassSelect name="ansatt" defaultValue={employeeFilter ?? ""} autoSubmit overlay className={calendar.employeePicker}
                                         options={[{ value: "", label: "Alle ansatte" },
                                             ...business.employees.map((e) => ({ value: e.id, label: `${e.name} ${e.lastName}` }))]}/>
                        </label>
                        <button type="submit" className={styles.secondaryButton}>Vis</button>
                    </form>
                </div>
            )}

            {!view && !business.openingHours.some((h) => h.dayOfWeek === weekdayOf(day)) && (
                <p className={styles.muted}>Stengt denne dagen.</p>
            )}

            {!view && bookings.length > 0 && (
                <DaySummary bookings={bookings}/>
            )}

            <GroupStrip bookings={bookings} hrefFor={hrefFor}/>

            {!year && <CalendarLegend place="top"/>}

            {year ? (
                <YearGrid year={day.slice(0, 4)} counts={counts} openingHours={business.openingHours}
                          dayHref={(date) => link({ dag: date, visning: undefined, ansatt: undefined })}
                          monthHref={(date) => link({ dag: date, visning: "maned" })}/>
            ) : plan ? null : month ? (
                <MonthGrid days={columns} month={day.slice(0, 7)} business={business}
                           dayHref={(date) => link({ dag: date, visning: undefined, ansatt: undefined })}
                           newHref={(date) => link({ dag: date, ny: "1" })}
                           hrefFor={hrefFor}/>
            ) : (
                <TimeGrid columns={columns} range={range} showEmployee={week} openingHours={business.openingHours}
                          hrefFor={hrefFor}
                          blockHref={(block) => link({ blokkering: block.id })}
                          pauseHref={(column) => link(week ? { dag: column.id, pause: "1" } : { pause: column.id })}
                          newHref={(column, minute) => link({
                              ny: "1",
                              tid: clock(minute),
                              // day view: the column is an employee; week view: the column is a day
                              ...(week ? { dag: column.id } : { for: column.id }),
                          })}/>
            )}

            {/* Phone: the same visits as a simple list (the grid is too narrow there). Plan: the list everywhere */}
            {!year && (
                <PhoneList columns={month ? columns.filter((c) => c.day.startsWith(day.slice(0, 7)))
                    : week || plan ? columns : [{ id: day, title: formatDay(day), day, bookings, blocks: blocksOn(blocks, day) }]}
                           hrefFor={hrefFor}
                           blockHref={(block) => link({ blokkering: block.id })} always={plan}
                           openingHours={business.openingHours}
                           pauseHref={month || plan ? undefined : (column) => link({ dag: column.day, pause: "1" })}/>
            )}
            {!year && <CalendarLegend place="bottom"/>}

            {selected && <BookingDetails booking={selected} closeHref={here} moveHref={link({ flytt: selected.id })}
                                         members={members} unread={unread}/>}
            {moving && (
                <MoveBookingForm booking={moving} employees={business.employees} date={osloDay(moving.startUtc)}
                                 time={formatTime(moving.startUtc)} view={view} closeHref={link({ bestilling: moving.id })}/>
            )}
            {pause && (
                <PauseDetails when={formatDay(pause.day)} hours={pause.hours} who={pause.who}
                              newHref={link({ pause: undefined, ny: "1", tid: pause.start, ...(pause.employeeId ? { for: pause.employeeId } : { dag: pause.day }) })}
                              closeHref={here}/>
            )}
            {selectedBlock && <TimeOffDetails block={selectedBlock} closeHref={here}/>}
            {newTimeOff && (
                <TimeOffForm employees={business.employees} date={day} employeeId={employeeFilter} view={view}
                             closeHref={here}/>
            )}
            {newBooking && (
                <NewBookingForm services={business.services} employees={business.employees} date={day}
                                time={newTime} employeeId={newEmployee ?? employeeFilter} view={view} closeHref={here}/>
            )}
        </main>
    );
}
