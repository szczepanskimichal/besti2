import type { Metadata } from "next";
import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import RegisterBusinessForm from "./RegisterBusinessForm";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Registrer bedriften din",
    alternates: { canonical: "/registrer-bedrift" },
    description: "Få kundene dine til å bestille time på nett.",
};

export default function RegisterBusinessPage() {
    return (
        <main className={styles.main}>
            <h1 className={styles.title}>Registrer bedriften din</h1>
            <p className={styles.lead}>Få kundene dine til å bestille time på nett.</p>
            <p className={styles.glad}><CrystalIcon name="stjerne"/>Vi gleder oss til å ha deg med i BESTI!</p>
            {/* BESTI's example page: see how a business page looks before signing up */}
            <p className={styles.demo}>
                Vil du se hvordan det ser ut først? <NextLink href="/besti-demo-studio">Se en eksempelside</NextLink>
            </p>
            <RegisterBusinessForm />
        </main>
    );
}