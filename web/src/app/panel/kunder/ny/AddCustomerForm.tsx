"use client";
import { useActionState } from "react";
import { addCustomerAction } from "../actions";
import type { FormState } from "@/lib/formState";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import formStyles from "../../tjenester/page.module.css";

// "Legg til kunde": name and phone, e-mail and the business's own note if they want
export default function AddCustomerForm() {
    const [state, formAction] = useActionState<FormState, FormData>(addCustomerAction, {});
    const value = (name: string) => state.values?.[name] ?? "";

    return (
        <form action={formAction} className={formStyles.form}>
            {state.error && <p className={formStyles.error} role="alert">{state.error}</p>}
            <label className={formStyles.field}>
                Navn
                <input name="name" required maxLength={100} autoComplete="off" defaultValue={value("name")}/>
            </label>
            <label className={formStyles.field}>
                Telefon
                <input name="phone" type="tel" inputMode="tel" required maxLength={20} placeholder="912 34 567"
                       autoComplete="off" defaultValue={value("phone")}/>
            </label>
            <label className={formStyles.field}>
                E-post (valgfritt)
                <input name="email" type="email" maxLength={250} autoComplete="off" defaultValue={value("email")}/>
            </label>
            <label className={formStyles.field}>
                Notat (valgfritt)
                <textarea name="note" maxLength={1000} rows={3} placeholder="Bare dere og de ansatte ser notatet"
                          defaultValue={value("note")}/>
            </label>
            <SubmitButton className={formStyles.primaryButton} pendingText="Lagrer…">Legg til kunde</SubmitButton>
        </form>
    );
}
