import type { Metadata } from "next";
import Link from "next/link";
import { getOfferUnsubscribe } from "@/lib/api";
import { privatePage } from "@/lib/site";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import { unsubscribeAction } from "./actions";
import styles from "../../registrer-bedrift/page.module.css";
import own from "./page.module.css";

export const metadata: Metadata = {
    title: "Meld deg av tilbud",
    robots: privatePage,
};

type UnsubscribePageProps = {
    searchParams: Promise<{ kode?: string; ferdig?: string }>;
};

// The "Meld meg av" link in every offer: works without logging in. Opening the link changes nothing
// (mail programs open links on their own), the button does
export default async function UnsubscribePage({ searchParams }: UnsubscribePageProps) {
    const { kode, ferdig } = await searchParams;
    const code = kode && /^[A-Za-z0-9_-]{20,64}$/.test(kode) ? kode : null;
    const businessName = code ? await getOfferUnsubscribe(code).catch(() => null) : null;

    return (
        <main className={styles.main}>
            {ferdig ? (
                <>
                    <h1 className={styles.title}>Du er meldt av</h1>
                    <p className={own.text}>Du får ikke flere tilbud derfra. Timene dine og kontoen din er som før.</p>
                </>
            ) : businessName ? (
                <>
                    <h1 className={styles.title}>Meld deg av tilbud</h1>
                    <p className={own.text}>
                        Vil du slutte å få tilbud på e-post fra <strong>{businessName}</strong>? Du får fortsatt
                        bekreftelser og påminnelser om timene dine.
                    </p>
                    <form action={unsubscribeAction} className={own.center}>
                        <input type="hidden" name="kode" value={code ?? ""}/>
                        <SubmitButton className={styles.primaryButton} pendingText="Melder av…">Meld meg av</SubmitButton>
                    </form>
                </>
            ) : (
                <>
                    <h1 className={styles.title}>Lenken virker ikke</h1>
                    <p className={own.text}>
                        Kanskje du allerede er meldt av. Du kan se og endre tilbudene dine i{" "}
                        <Link href="/min-besti/profil#tilbud">Min BESTI</Link>.
                    </p>
                </>
            )}
        </main>
    );
}
