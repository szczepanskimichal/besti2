import type { Metadata } from "next";
import NextLink from "next/link";
import { cookies } from "next/headers";
import { NEXT_COOKIE } from "@/lib/auth";
import { confirmEmail, type SignupBooking } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import Welcome from "@/components/Welcome/Welcome";
import welcome from "@/components/Welcome/Welcome.module.css";
import styles from "../logg-inn/page.module.css";
import { privatePage } from "@/lib/site";

export const metadata: Metadata = { title: "Bekreft e-post", robots: privatePage };

type Props = {
    searchParams: Promise<{ id?: string; kode?: string }>;
};

// The link in the confirmation mail opens this page; it confirms the email right away
// and welcomes the new besti with the crystal star (only here, so it is seen once)
export default async function ConfirmEmailPage({ searchParams }: Props) {
    const { id, kode } = await searchParams;
    const confirmed = id && kode ? await confirmEmail(id, kode) : null;
    if (!confirmed) {
        return (
            <main className={styles.main}>
                <h1 className={styles.title}>Lenken virker ikke</h1>
                <p className={styles.muted}>
                    Lenken er ugyldig eller utløpt. Prøv å registrere deg på nytt, eller kontakt oss.
                </p>
            </main>
        );
    }

    // Signed up during a booking (same browser): back to the chosen time after logging in
    const next = (await cookies()).get(NEXT_COOKIE)?.value;
    if (confirmed.isBusiness) {
        return (
            <Welcome title="Velkommen til BESTI!" text="E-posten er bekreftet. Logg inn for å sette opp bedriften.">
                <NextLink href="/logg-inn" className={welcome.go}>Logg inn</NextLink>
            </Welcome>
        );
    }
    // Signed up right under a chosen time: the click has just booked it (or says why not)
    if (confirmed.booking) {
        return <BookedOnConfirm booking={confirmed.booking} firstName={confirmed.firstName}/>;
    }
    return (
        <Welcome big title={confirmed.firstName ? `Velkommen, ${confirmed.firstName}!` : "Velkommen!"}
                 text="Nå er du en BESTI">
            <NextLink href={`/logg-inn?neste=${encodeURIComponent(next ?? "/")}`} className={welcome.go}>
                {continueLabel(next)}
            </NextLink>
        </Welcome>
    );
}

// The button says where it goes: an employee invitation, a friend's BESTI sammen invitation, or the chosen time
function continueLabel(next: string | undefined): string {
    if (!next) {
        return "Finn din første time";
    }
    if (next.startsWith("/ansatt")) {
        return "Fortsett til invitasjonen";
    }
    if (next.startsWith("/invitasjon")) {
        return "Se invitasjonen";
    }
    return "Fortsett bestillingen";
}

function BookedOnConfirm({ booking, firstName }: { booking: SignupBooking; firstName: string | null }) {
    if (booking.outcome === "Created") {
        return (
            <Welcome big title="Timen er bestilt!"
                     text={`${firstName ? `Velkommen til BESTI, ${firstName}. ` : ""}Timen ${formatDateTime(booking.startUtc)} er sendt til bedriften, og du får bekreftelse på e-post.`}>
                <NextLink href={`/logg-inn?neste=${encodeURIComponent("/min-besti")}`} className={welcome.go}>
                    Logg inn og se timen
                </NextLink>
            </Welcome>
        );
    }
    // The account is ready, but the time could not be booked (taken meanwhile, too old ...): pick a new one
    const query = new URLSearchParams({ tjeneste: booking.serviceId });
    if (booking.extraServiceIds && booking.extraServiceIds.length > 0) {
        query.set("ekstra", booking.extraServiceIds.join(","));
    }
    const again = `/${booking.businessSlug}/bestill?${query}`;
    return (
        <Welcome title={firstName ? `Velkommen, ${firstName}!` : "Velkommen!"}
                 text={`Kontoen din er klar. ${booking.message ?? "Timen kunne ikke bestilles. Velg en ny tid."}`}>
            <NextLink href={`/logg-inn?neste=${encodeURIComponent(again)}`} className={welcome.go}>
                Velg en ny tid
            </NextLink>
        </Welcome>
    );
}
