import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { getToken } from "@/lib/auth";
import PanelNav from "../../PanelNav";
import panel from "../../page.module.css";
import styles from "../page.module.css";
import AddCustomerForm from "./AddCustomerForm";

export const metadata: Metadata = { title: "Legg til kunde" };

// One customer typed in by hand, for businesses that have their customers in the phone or a notebook
export default async function AddCustomerPage() {
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn");
    }

    return (
        <main className={panel.main}>
            <PanelNav title="Legg til kunde"/>
            <Link href="/panel/kunder" className={styles.back}>← Alle kunder</Link>
            <section aria-label="Ny kunde">
                <AddCustomerForm/>
                <p className={styles.noteHint}>
                    Kunden får ingen e-post eller SMS fra BESTI. Bestiller kunden senere med samme telefonnummer,
                    kobles bestillingen til kortet. Har dere mange kunder, er det raskere å{" "}
                    <Link href="/panel/kunder/importer">importere dem fra en fil</Link>.
                </p>
            </section>
        </main>
    );
}
