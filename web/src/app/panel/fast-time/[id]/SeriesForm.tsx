"use client";
import { useActionState } from "react";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { makeSeriesAction } from "./actions";
import styles from "./page.module.css";

const WEEKS = [2, 3, 4, 5, 6, 7, 8];

// "Hvor ofte?": every 2 to 8 weeks, 4 is the usual for a haircut
export default function SeriesForm({ bookingId, day }: { bookingId: string; day: string }) {
    const [state, formAction] = useActionState<FormState, FormData>(makeSeriesAction, {});
    const chosen = state.values?.weeks ?? "4";
    return (
        <form action={formAction} className={styles.form}>
            {state.error && <p className={styles.error} role="alert">{state.error}</p>}
            <input type="hidden" name="bookingId" value={bookingId}/>
            <input type="hidden" name="dag" value={day}/>
            <fieldset className={styles.weeks}>
                <legend className={styles.legend}>Hvor ofte?</legend>
                {WEEKS.map((weeks) => (
                    <label key={weeks} className={styles.week}>
                        <input type="radio" name="weeks" value={weeks} defaultChecked={String(weeks) === chosen}/>
                        <span>Hver {weeks}. uke</span>
                    </label>
                ))}
            </fieldset>
            <SubmitButton className={styles.primary} pendingText="Lager timene…">Gjør til fast time</SubmitButton>
        </form>
    );
}
