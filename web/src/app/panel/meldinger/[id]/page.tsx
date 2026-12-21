import type { Metadata } from "next";
import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { getPanelBookingChat } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatTime, osloDay } from "@/lib/format";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import BookingChat from "@/components/BookingChat/BookingChat";
import { sendPanelMessageAction } from "../actions";
import panel from "../../page.module.css";
import styles from "@/components/BookingChat/page.module.css";

export const metadata: Metadata = { title: "Meldinger" };

// "Meldinger" with the customer about one visit
export default async function PanelMessagesPage({ params }: { params: Promise<{ id: string }> }) {
    const { id } = await params;
    const token = await getToken();
    if (!token) {
        redirect(`/logg-inn?neste=/panel/meldinger/${encodeURIComponent(id)}`);
    }
    const chat = await getPanelBookingChat(token, id);
    if (!chat) {
        notFound();
    }
    const firstName = chat.customerName.split(" ")[0];
    const visit = `/panel?${new URLSearchParams({ dag: osloDay(chat.startUtc), bestilling: chat.bookingId })}`;

    return (
        <main className={`${panel.main} ${styles.main}`}>
            <Link href={visit} className={styles.back}>← Til timen</Link>
            <h1 className={panel.title}>Meldinger</h1>
            <p className={styles.about}>
                <span className={styles.business}>{chat.customerName}</span>
                <br/>
                <CrystalIcon name="stjerne"/> {chat.serviceName} hos {chat.employeeName},{" "}
                {formatDate(chat.startUtc)} kl. {formatTime(chat.startUtc)}
            </p>
            <p className={styles.hint}>Bare dere og {firstName} ser disse meldingene.</p>
            <BookingChat chat={chat} otherName={firstName} action={sendPanelMessageAction} side="panel"/>
        </main>
    );
}
