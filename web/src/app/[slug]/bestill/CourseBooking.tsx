import NextLink from "next/link";
import { getCourseDates, getMe, hasOfferConsent } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { formatCourseDate, formatPrice, osloDay } from "@/lib/format";
import type { BusinessDetails, Service } from "@/lib/types";
import FreeCancelPill from "@/components/FreeCancelPill/FreeCancelPill";
import { isInsideFreeCancel } from "@/lib/freeCancel";
import DemoBanner, { DemoBar } from "@/components/DemoBanner/DemoBanner";
import BookingForm from "./BookingForm";
import styles from "./page.module.css";
import { pageThemeCss } from "@/lib/pageThemes";
import ThemeTicket from "./ThemeTicket";
import LoginToBook from "./LoginToBook";
import kurs from "./CourseBooking.module.css";

type CourseBookingProps = {
    business: BusinessDetails;
    service: Service;
    courseDateId?: string;
    source?: string;
    tipsCode?: string;
};

// Kurs and group classes: the customer picks one of the course dates (with places left) instead of a free time
export default async function CourseBooking({ business, service, courseDateId, source, tipsCode }: CourseBookingProps) {
    const token = await getToken();
    const [dates, me, offersOn] = await Promise.all([
        getCourseDates(service.id),
        token ? getMe(token) : null,
        token ? hasOfferConsent(token, business.id).catch(() => false) : false,
    ]);
    const chosen = dates?.find((d) => d.id === courseDateId && d.placesLeft > 0);

    function courseUrl(id?: string) {
        const query = new URLSearchParams({ tjeneste: service.id });
        if (id) {
            query.set("kurs", id);
        }
        if (source) {
            query.set("kilde", source);
        }
        if (tipsCode) {
            query.set("tips", tipsCode);
        }
        return `/${business.slug}/bestill?${query}`;
    }

    const currentUrl = courseUrl(chosen?.id);

    // "Velg bakgrunn for siden": the booking page follows the firm's background too
    const theme = pageThemeCss(business.pageTheme);
    const themed = theme !== "classic";

    return (
        <main className={themed ? `${styles.main} ${styles.themed} themedBooking` : styles.main} data-theme={themed ? theme : undefined}>
            {themed && <div className={styles.backdrop} aria-hidden="true"/>}
            <NextLink href={`/${business.slug}`} className={styles.back}>← Tilbake til {business.name}</NextLink>
            {business.isDemo && <DemoBanner slug={business.slug}/>}

            <ThemeTicket theme={business.pageTheme} businessName={business.name} serviceName={service.name}/>
            <h1 className={styles.title}>Bestill {service.name}</h1>
            <p className={styles.muted}>
                Kurs · maks {service.maxParticipants} deltakere · {formatPrice(service.priceNok, service.priceType)} per plass
            </p>

            <h2 className={styles.sectionTitle}>Velg kursdato</h2>
            {!dates || dates.length === 0 ? (
                <p className={styles.muted}>
                    Ingen kursdatoer er lagt ut ennå. Følg med, eller kontakt {business.name}
                    {business.phoneNumber ? <> på <a href={`tel:${business.phoneNumber}`}>{business.phoneNumber}</a></> : null}.
                </p>
            ) : (
                <ul className={kurs.dates}>
                    {dates.map((date) => {
                        const full = date.placesLeft === 0;
                        const content = (
                            <>
                                <span className={kurs.when}>{formatCourseDate(date.startUtc, date.endUtc)}</span>
                                <span className={kurs.who}>Hos {date.employeeName}</span>
                                <span className={full ? kurs.full : kurs.left}>
                                    {full ? "Fullt" : date.placesLeft === 1 ? "1 plass igjen" : `${date.placesLeft} plasser igjen`}
                                </span>
                            </>
                        );
                        return (
                            <li key={date.id}>
                                {full ? (
                                    <span className={`${kurs.date} ${kurs.dateFull}`} aria-disabled="true">{content}</span>
                                ) : (
                                    <NextLink href={`${courseUrl(date.id)}#dine-opplysninger`}
                                              className={date.id === chosen?.id ? `${kurs.date} ${kurs.dateChosen}` : kurs.date}
                                              aria-current={date.id === chosen?.id ? "true" : undefined}>
                                        {content}
                                    </NextLink>
                                )}
                            </li>
                        );
                    })}
                </ul>
            )}
            {courseDateId && !chosen && (
                <p className={styles.error} role="alert">Den valgte kursdatoen er full eller finnes ikke lenger. Velg en annen.</p>
            )}

            {chosen && (
                <section id="dine-opplysninger" className={styles.nextStep}>
                    <h2 className={styles.sectionTitle}>Dine opplysninger</h2>
                    <p className={styles.muted}>
                        {formatCourseDate(chosen.startUtc, chosen.endUtc)} hos {chosen.employeeName}
                    </p>
                    <div className={styles.cancelRow}>
                        <FreeCancelPill hours={business.freeCancelHours}
                                        tooLate={isInsideFreeCancel(chosen.startUtc, business.freeCancelHours)}/>
                    </div>
                    {!me && <LoginToBook next={`${currentUrl}#dine-opplysninger`}/>}
                    {me?.isBusiness && (
                        <p className={styles.muted}>Du er logget inn som bedrift. Logg inn med en kundekonto for å
                            bestille.</p>
                    )}
                    {me && !me.isBusiness && (
                        <BookingForm businessSlug={business.slug} serviceId={service.id} employeeId={chosen.employeeId}
                                     startUtc={chosen.startUtc} date={osloDay(chosen.startUtc)} units={1}
                                     fullName={me.fullName} email={me.email} phone={me.phone}
                                     businessName={business.name} offersOn={offersOn} source={source}
                                     tipsCode={tipsCode} atCustomer={false} courseDateId={chosen.id}/>
                    )}
                </section>
            )}
            {business.isDemo && <DemoBar slug={business.slug}/>}
        </main>
    );
}
