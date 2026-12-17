"use client";
import { useActionState } from "react";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import GlassSelect from "@/components/GlassSelect/GlassSelect";
import { addCourseDateAction } from "./actions";
import styles from "../../tjenester.module.css";
import kurs from "./kurs.module.css";

type CourseDateFormProps = {
    serviceId: string;
    employees: { id: string; name: string }[];
    // A sensible first suggestion: the service length from 10:00
    defaultTo: string;
    minDate: string;
};

// "Legg til kursdato": the first day, the hours (the same every day) and how many days in a row
export default function CourseDateForm({ serviceId, employees, defaultTo, minDate }: CourseDateFormProps) {
    const [state, formAction] = useActionState<FormState, FormData>(addCourseDateAction, {});
    const value = (field: string, fallback = "") => state.values?.[field] ?? fallback;
    return (
        <form action={formAction} className={styles.form}>
            {state.error && <p className={styles.error} role="alert">{state.error}</p>}
            <input type="hidden" name="serviceId" value={serviceId}/>
            <div className={kurs.row}>
                <label className={styles.field}>
                    Første dag
                    <input name="date" type="date" required min={minDate} defaultValue={value("date")}/>
                </label>
                <label className={styles.field}>
                    Antall dager på rad
                    <input name="days" type="number" required min={1} max={7} step={1} defaultValue={value("days", "1")}/>
                </label>
            </div>
            <div className={kurs.row}>
                <label className={styles.field}>
                    Fra kl.
                    <input name="fromTime" type="time" required step={300} defaultValue={value("fromTime", "10:00")}/>
                </label>
                <label className={styles.field}>
                    Til kl.
                    <input name="toTime" type="time" required step={300} defaultValue={value("toTime", defaultTo)}/>
                </label>
            </div>
            <label className={styles.field}>
                Hvem holder kurset?
                <GlassSelect key={value("employeeId", employees[0]?.id)} name="employeeId"
                             defaultValue={value("employeeId", employees[0]?.id)}
                             options={employees.map((e) => ({ value: e.id, label: e.name }))}/>
            </label>
            <small className={styles.fieldHint}>
                Samme tid hver dag. Den som holder kurset er opptatt for andre kunder i kurstiden.
            </small>
            <SubmitButton className={styles.primaryButton} pendingText="Lagrer…">Legg til kursdato</SubmitButton>
        </form>
    );
}
