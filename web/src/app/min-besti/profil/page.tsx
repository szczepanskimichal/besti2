import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getMyOfferConsents, getMyProfile } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatMonth, osloDay } from "@/lib/format";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import MinBestiTabs from "@/components/MinBestiTabs/MinBestiTabs";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import ProfileForms from "./ProfileForms";
import { stopOffersAction } from "./actions";
import panelStyles from "../../panel/page.module.css";
import styles from "./page.module.css";

export const metadata: Metadata = {
    title: "Min profil",
};

// "Min profil": name and phone, password, "Tilbud på e-post" and "Slett konto"
export default async function ProfilePage({ searchParams }: { searchParams: Promise<{ tilbud?: string }> }) {
    const { tilbud } = await searchParams;
    const token = await getToken();
    if (!token) {
        redirect("/logg-inn?neste=/min-besti/profil");
    }
    // null = not a customer (a business owner) or logged out
    const profile = await getMyProfile(token);
    if (!profile) {
        redirect("/panel");
    }

    const offers = await getMyOfferConsents(token).catch(() => null) ?? [];
    const firstName = profile.fullName.split(" ")[0];
    // "Ida Nordmann" -> "IN"
    const initials = profile.fullName.split(" ").filter(Boolean).slice(0, 2).map((part) => part[0].toUpperCase()).join("");

    return (
        <main className={panelStyles.main}>
            <h1 className={styles.title}>Min BESTI</h1>
            <MinBestiTabs/>
            <section className={styles.me}>
                <span className={styles.initials} aria-hidden="true">{initials}</span>
                <div>
                    <p className={styles.hello}>Hei, {firstName}! <CrystalIcon name="stjerne"/></p>
                    {profile.createdUtc && (
                        <p className={styles.since}>Din BESTI siden {formatMonth(osloDay(profile.createdUtc).slice(0, 7))}</p>
                    )}
                    <p className={styles.email}>{profile.email}</p>
                </div>
            </section>
            <div className={styles.sections}>
                <ProfileForms profile={profile}/>
                <section id="tilbud" className={styles.card}>
                    <h2 className={styles.heading}>Tilbud på e-post</h2>
                    {tilbud === "av" && <p className={styles.saved} role="status">Du får ikke flere tilbud derfra.</p>}
                    {offers.length === 0 ? (
                        <p className={panelStyles.muted}>
                            Du får ingen tilbud. Vil du ha tilbud fra en salong, kryss av for det når du bestiller.
                        </p>
                    ) : (
                        <>
                            <p className={panelStyles.muted}>
                                Disse bedriftene kan sende deg tilbud, høyst to i måneden. BESTI deler aldri e-posten din
                                med andre.
                            </p>
                            <ul className={styles.offerList}>
                                {offers.map((offer) => (
                                    <li key={offer.businessId}>
                                        <span>
                                            <a href={`/${offer.businessSlug}`}>{offer.businessName}</a>
                                            <span className={panelStyles.muted}> · {offer.city}</span>
                                        </span>
                                        <form action={stopOffersAction}>
                                            <input type="hidden" name="businessId" value={offer.businessId}/>
                                            <SubmitButton className={panelStyles.secondaryButton} pendingText="…">Meld av</SubmitButton>
                                        </form>
                                    </li>
                                ))}
                            </ul>
                        </>
                    )}
                </section>
            </div>
        </main>
    );
}
