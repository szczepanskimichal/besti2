import { pageThemeCss } from "@/lib/pageThemes";
import styles from "./page.module.css";

// "Velg bakgrunn for siden": the booking page stays BESTI, only a small neon ticket at the top (firm and service)
// carries the firm's background colour, so the customer feels they are still at the same place
export default function ThemeTicket({ theme, businessName, serviceName }: { theme?: string | null; businessName: string; serviceName: string }) {
    const css = pageThemeCss(theme);
    if (css === "classic") return null;
    return (
        <p className={styles.ticket} data-theme={css}>
            <span className={styles.ticketFirm}>{businessName}</span>
            <span>{serviceName}</span>
        </p>
    );
}
