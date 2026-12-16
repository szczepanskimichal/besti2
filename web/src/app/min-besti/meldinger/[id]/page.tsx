import type { Metadata } from "next";
import Link from "next/link";
import { notFound, redirect } from "next/navigation";
import { getMyBookingChat } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatDate, formatTime } from "@/lib/format";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import BookingChat from "@/components/BookingChat/BookingChat";
import { sendMyMessageAction } from "../actions";
import panel from "../../../panel/page.module.css";
import styles from "@/components/BookingChat/page.module.css";

export const metadata: Metadata = { title: "Meldinger" };

// "Meldinger" with the business about one visit
export default async function MyMessagesPage({ params }: { params: Promise<{ id: string }> }) {
    const { id } = await params;
    const token = await getToken();
    if (!token) {
        redirect(`/logg-inn?neste=/min-besti/meldinger/${encodeURIComponent(id)}`);
    }
    const chat = await getMyBookingChat(token, id);
    if (!chat) {
        notFound();
    }

    return (
        <main className={`${panel.main} ${styles.main}`}>
            <Link href={`/min-besti#time-${chat.bookingId}`} className={styles.back}>← Min BESTI</Link>
            <h1 className={panel.title}>Meldinger</h1>
            <p className={styles.about}>
                <Link href={`/${chat.businessSlug}`} className={styles.business}>{chat.businessName}</Link>
                <br/>
                <CrystalIcon name="stjerne"/> {chat.serviceName} hos {chat.employeeName},{" "}
                {formatDate(chat.startUtc)} kl. {formatTime(chat.startUtc)}
            </p>
            <p className={styles.hint}>Bare du og {chat.businessName} ser disse meldingene.</p>
            <BookingChat chat={chat} otherName={chat.businessName} action={sendMyMessageAction}/>
        </main>
    );
}
