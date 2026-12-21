import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getMe, getReferrer } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { privatePage } from "@/lib/site";
import RegisterBusinessForm from "../RegisterBusinessForm";
import HelpBox from "../HelpBox";
import { registerForMeAction } from "../actions";
import styles from "../page.module.css";

export const metadata: Metadata = { title: "Registrer bedriften din", robots: privatePage };

type FinishProps = {
    searchParams: Promise<{ verv?: string }>;
};

// After "Fortsett med Google" on Registrer bedrift: the account exists, only the business is filled in
export default async function FinishBusinessSignupPage({ searchParams }: FinishProps) {
    const { verv } = await searchParams;
    const token = await getToken();
    const next = `/registrer-bedrift/fullfor${verv ? `?verv=${encodeURIComponent(verv)}` : ""}`;
    if (!token) {
        redirect(`/logg-inn?neste=${encodeURIComponent(next)}`);
    }
    const me = await getMe(token);
    if (!me) {
        redirect(`/logg-inn?neste=${encodeURIComponent(next)}`);
    }
    if (me.isBusiness) {
        redirect("/panel");
    }
    const referrer = verv ? await getReferrer(verv) : null;
    return (
        <main className={styles.main}>
            <h1 className={styles.title}>Nesten ferdig!</h1>
            <p className={styles.lead}>Fyll inn bedriften, så er du i gang.</p>
            <p className={styles.demo}>Du er logget inn som <strong>{me.email}</strong>.</p>
            <RegisterBusinessForm action={registerForMeAction} withLogin={false} method="google"
                                  referralCode={referrer ? verv!.trim().toUpperCase() : undefined}/>
            <HelpBox/>
        </main>
    );
}
