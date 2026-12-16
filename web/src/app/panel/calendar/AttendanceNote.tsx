import type { PanelBooking } from "@/lib/types";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import calendar from "../calendar.module.css";

// "Bekreft at du kommer": shown only for a confirmed visit that has not started. The reminder the day before
// asks the customer; this says what they answered. BESTI never cancels anything by itself: the business decides
export function asksAttendance(booking: PanelBooking): boolean {
    return booking.attendance === "Spurt" && comingAndConfirmed(booking);
}

function comingAndConfirmed(booking: PanelBooking): boolean {
    return booking.status === "Bekreftet" && new Date(booking.startUtc).getTime() > Date.now();
}

export default function AttendanceNote({ booking }: { booking: PanelBooking }) {
    if (!comingAndConfirmed(booking)) {
        return null;
    }
    if (booking.attendance === "Kommer") {
        return <p className={calendar.attendYes}><CrystalIcon name="tommel"/> Kunden har svart «Ja, jeg kommer»</p>;
    }
    if (booking.attendance !== "Spurt") {
        return null;
    }
    const waiting = booking.waitlistCount;
    return (
        <div className={calendar.attendNo}>
            <p><strong>Ikke bekreftet ennå.</strong> Kunden fikk «Kommer du?» med påminnelsen, men har ikke svart.</p>
            <p>
                Ring gjerne <a href={`tel:${booking.customerPhone}`}>{booking.customerPhone}</a>.{" "}
                {waiting > 0
                    ? `${waiting} ${waiting === 1 ? "kunde står" : "kunder står"} på venteliste denne dagen og får beskjed hvis dere avlyser timen.`
                    : "Avlyser dere timen, får kundene på ventelisten beskjed om ledig tid."}
                {" "}BESTI avlyser aldri noe av seg selv.
            </p>
        </div>
    );
}
