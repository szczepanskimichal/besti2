import { Metadata } from "next";
import { Fragment } from "react";
import { preload } from "react-dom";
import NextLink from "next/link";
import { notFound, permanentRedirect } from "next/navigation";
import { getBusinessBySlug, getBusinessPreview, getBusinessReviews, getMe, getMyFavoriteIds, getMyLoyalty, getRedirectSlug, getTipsInvite } from "@/lib/api";
import { headers } from "next/headers";
import { getToken } from "@/lib/auth";
import { bookingSourceFrom } from "@/lib/bookingSources";
import { getCategoryLabel } from "@/lib/categories";
import { formatDate, formatPrice } from "@/lib/format";
import { isNewOnBesti } from "@/lib/newOnBesti";
import { privatePage, SITE_URL } from "@/lib/site";
import { localPath, localTitle } from "@/lib/localPages";
import { weekdays } from "@/lib/weekdays";
import BusinessLogo from "@/components/BusinessLogo/BusinessLogo";
import Stars from "@/components/Stars/Stars";
import VerifiedBadge from "@/components/VerifiedBadge/VerifiedBadge";
import FavoriteButton from "./FavoriteButton";
import ShareButton from "@/components/ShareButton/ShareButton";
import HelpfulButton from "./HelpfulButton";
import ReportButton from "@/components/Report/ReportButton";
import StampCard from "@/components/StampCard/StampCard";
import TipsShare from "@/components/TipsShare/TipsShare";

import styles from "./page.module.css";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import { groupServices, serviceCategories } from "@/lib/serviceGroups";
import { pageThemeCss } from "@/lib/pageThemes";
import JsonLd from "@/components/JsonLd/JsonLd";
import { businessJsonLd } from "@/lib/structuredData";
import FreeCancelPill from "@/components/FreeCancelPill/FreeCancelPill";
import DemoBanner, { DemoBar } from "@/components/DemoBanner/DemoBanner";
import PreviewBanner, { PreviewBar } from "@/components/DemoBanner/PreviewBanner";
import { exampleReviewsFor } from "@/lib/demoPages";
import { gluedLinkTarget } from "@/lib/gluedLinks";


type Props = {
    params: Promise<{ slug: string }>;
    // forhandsvis = "Forslag til {Firma}": the secret preview link of a hidden page BESTI set up
    searchParams: Promise<{ vurderinger?: string; utm_source?: string; tips?: string; forhandsvis?: string }>;
};

// The newest reviews first; "Vis alle" shows up to 500 (a page with thousands would be megabytes on a phone)
const FirstReviews = 20;

// Title, description and link preview per business (for Google, Messenger, SMS)
export async function generateMetadata({ params, searchParams }: Props): Promise<Metadata> {
    const { slug } = await params;
    const { forhandsvis } = await searchParams;
    const business = await getBusinessBySlug(slug);
    // The preview link: never for Google, and the secret link is not sent on to other sites
    const preview = !business && forhandsvis ? await getBusinessPreview(slug, forhandsvis) : null;
    if (preview) {
        return { title: `Forslag til ${preview.name}`, robots: privatePage, referrer: "no-referrer" };
    }
    if (!business) {
        return { title: "Fant ikke bedriften" };
    }
    const title = `${business.name} – Bestill time i ${business.city}`;
    // Google shows about 155 characters: a short own text gets the general sentence after it
    const general = `Se tjenester, priser og ledige tider hos ${business.name} i ${business.city}, og bestill time på nett.`;
    const own = business.description?.trim();
    const description = !own ? general
        : own.length >= 70 ? own.slice(0, 155)
        : `${own.replace(/[.!]?$/, ".")} ${general}`.slice(0, 155);
    return {
        title,
        description,
        alternates: { canonical: `/${business.slug}` },
        // BESTI's example page is for businesses we send the link to, not for Google
        ...(business.isDemo ? { robots: privatePage } : {}),
        openGraph: {
            title,
            description,
            // The cover photo, else the logo, else BESTI's own picture (app/opengraph-image.jpg)
            images: [business.gallery[0]?.url ?? business.logoUrl ?? "/opengraph-image.jpg"],
        },
    };
}
export default async function BusinessPage({ params, searchParams }: Props) {
    const { slug } = await params;
    const query = await searchParams;
    const allReviews = query.vurderinger === "alle";
    // A visible page, or (with the secret link) the hidden page BESTI set up and wants to show the owner
    const business = await getBusinessBySlug(slug)
        ?? (query.forhandsvis ? await getBusinessPreview(slug, query.forhandsvis) : null);
    if (!business) {
        // A shared link with the next line glued on (e.g. /for-bedrifterSpørsmål): send to the right page
        const target = gluedLinkTarget(slug);
        if (target) {
            const search = new URLSearchParams(
                Object.entries(query).filter((entry): entry is [string, string] => typeof entry[1] === "string"));
            permanentRedirect(`/${target}${search.size > 0 ? `?${search}` : ""}`);
        }
        // An old address (the firm got a shorter one): send visitors and Google on for good
        const current = await getRedirectSlug(slug);
        if (current) {
            const search = new URLSearchParams(
                Object.entries(query).filter((entry): entry is [string, string] => typeof entry[1] === "string"));
            permanentRedirect(`/${current}${search.size > 0 ? `?${search}` : ""}`);
        }

        notFound();
    }

    // "Forslag til {Firma}": shown like the real page, but nobody can book and nothing is counted or saved
    const preview = business.isHidden;
    const token = await getToken();
    // "Hvor kommer kundene fra?": carried to the booking in the address, never stored in the browser
    // "Tips en venn": a friend's share link. Only when the business has a stamp card and the code is real
    const tipsFrom = query.tips && business.loyaltyVisits ? await getTipsInvite(query.tips, business.id) : null;
    const tipsCode = tipsFrom ? query.tips!.toUpperCase() : null;
    const source = tipsFrom ? "venn" : bookingSourceFrom(query.utm_source, (await headers()).get("referer"), SITE_URL, slug);
    const [reviews, me] = await Promise.all([
        // With the login: which reviews the reader already marked "Nyttig"
        getBusinessReviews(business.id, token, allReviews ? 500 : FirstReviews),
        token ? getMe(token).catch(() => null) : null,
    ]);
    // The heart is for customers; a business account has no Min Besti
    const customer = me && token && !me.isBusiness ? token : null;
    const [favoriteIds, loyaltyCards] = customer
        ? await Promise.all([getMyFavoriteIds(customer), business.loyaltyVisits ? getMyLoyalty(customer) : []])
        : [null, []];
    const saved = favoriteIds ? favoriteIds.includes(business.id) : null;
    const myCard = loyaltyCards.find((c) => c.businessId === business.id);

    // OpenStreetMap embed: small box around the business with a marker
    const d = 0.005;
    const lat = business.latitude;
    const lon = business.longitude;
    const mapUrl =
        lat !== null && lon !== null
            ? `https://www.openstreetmap.org/export/embed.html?bbox=${[lon - d, lat - d, lon + d, lat + d].join(",")}&layer=mapnik&marker=${lat},${lon}`
            : null;

    // The first gallery photo is the big picture at the top, like a cover on Instagram
    const cover = business.gallery[0]?.url;
    // "Velg bakgrunn for siden": the firm's own background behind «Tjenester» (BESTI Classic = the page as before)
    const theme = pageThemeCss(business.pageTheme);
    const themed = theme !== "classic";
    // A background image is found late by the browser: ask for it first, it is the biggest thing on the screen
    if (cover) preload(cover, { as: "image", fetchPriority: "high" });
    const isNew = isNewOnBesti(business.joinedUtc);
    const hoursList = (
        <dl className={styles.hours}>
            {weekdays.map((w) => {
                const hours = business.openingHours.find((h) => h.dayOfWeek === w.day);
                return (
                    <Fragment key={w.day}>
                        <dt>{w.label}</dt>
                        <dd>
                            {hours ? `${hours.opensAt.slice(0, 5)}–${hours.closesAt.slice(0, 5)}` : "Stengt"}
                            {hours?.breakStart && hours.breakEnd && (
                                <span className={styles.breakTime}>
                                    {" "}(pause {hours.breakStart.slice(0, 5)}–{hours.breakEnd.slice(0, 5)})
                                </span>
                            )}
                        </dd>
                    </Fragment>
                );
            })}
        </dl>
    );

    return (
        <main className={themed ? `${styles.main} ${styles.themed}` : styles.main} data-theme={theme}>
            {themed && <div className={styles.backdrop} aria-hidden="true"/>}
            {!business.isDemo && !preview && <JsonLd data={businessJsonLd(business, reviews)}/>}
            <NextLink href="/" className={styles.back}>← Tilbake til alle bedrifter</NextLink>
            {business.isDemo && <DemoBanner slug={business.slug}/>}
            {preview && <PreviewBanner name={business.name}/>}
            {tipsFrom && (
                <p className={styles.tipsBanner} role="status">
                    <CrystalIcon name="hjerte"/>
                    <span>
                        <strong>{tipsFrom}</strong> har tipset deg om {business.name}. Bestill din første time her, så
                        får dere begge et stempel på stempelkortet etter besøket.
                    </span>
                </p>
            )}

            <header className={[styles.hero, isNew && styles.heroNew, cover && styles.heroPhoto].filter(Boolean).join(" ")}
                    style={cover ? { backgroundImage: `url("${cover}")` } : undefined}>
                {/* New business: a stamp for the first week after it joined */}
                {isNew && <span className={styles.stamp}>Ny på<br/>BESTI</span>}
                <div className={styles.top}>
                    <BusinessLogo name={business.name} category={business.category} logoUrl={business.logoUrl} size="large" />
                    {!me?.isBusiness && !business.isDemo && !preview && <FavoriteButton businessId={business.id} slug={business.slug} saved={saved}/>}
                    {/* The public address does not open yet on a preview */}
                    {!preview && <ShareButton path={`/${business.slug}`} title={business.name} className={styles.share}
                                 text={`${business.name} i ${business.city} – bestill time på BESTI`}/>}
                </div>
                <h1 className={styles.title}>{business.name}</h1>
                <p className={styles.meta}>{getCategoryLabel(business.category)} · {business.city}</p>
                {business.verifiedUtc && (
                    <p className={styles.verified}>
                        <VerifiedBadge href="/aerlig-booking#verifisert"/>
                        <span className={styles.muted}>
                            Sjekket i Brønnøysundregistrene {formatDate(business.verifiedUtc)}
                        </span>
                    </p>
                )}
                {/* Average only from 3 reviews (same limit as in the search), before that only the count */}
                {reviews.average !== null && reviews.count >= 3 ? (
                    <a href="#vurderinger" className={styles.rating}>
                        <Stars value={reviews.average}/> {reviews.average.toString().replace(".", ",")} · {reviews.count} vurderinger
                    </a>
                ) : (
                    reviews.count > 0 && (
                        <a href="#vurderinger" className={styles.rating}>
                            {reviews.count} {reviews.count === 1 ? "vurdering" : "vurderinger"}
                        </a>
                    )
                )}
                {business.services.length > 0 && (
                    <a href="#tjenester" className={styles.heroButton}>Se tjenester og bestill</a>
                )}
            </header>

            {/* Computer: services and reviews on the left, address and opening hours on the right.
                Phone: one column, in the order set by the "order" classes */}
            <div className={styles.layout}>
                <div className={styles.content}>
                    {business.gallery.length > 1 && (
                        <section className={styles.orderGallery}>
                            <h2 className={styles.sectionTitle}>Bilder</h2>
                            <ul className={styles.gallery}>
                                {business.gallery.map((image) => (
                                    <li key={image.id}>
                                        {/* Opens the full photo in a new tab */}
                                        <a href={image.url} target="_blank" rel="noreferrer">
                                            {/* eslint-disable-next-line @next/next/no-img-element -- our own resized WebP from the API */}
                                            <img src={image.url} alt={`Bilde fra ${business.name}`} loading="lazy" className={styles.galleryImage}/>
                                        </a>
                                    </li>
                                ))}
                            </ul>
                        </section>
                    )}
                    <section id="tjenester" className={themed ? `${styles.orderServices} ${styles.zone}` : styles.orderServices}>
                        <h2 className={styles.sectionTitle}>Tjenester</h2>
                        {business.description && <p className={styles.description}>{business.description}</p>}
                        {groupServices(business.services).map((group) => (
                        <div key={group.category ?? "uten"}>
                        {group.category
                            ? <h3 className={styles.serviceGroup}>{group.category}</h3>
                            : serviceCategories(business.services).length > 0 && <h3 className={styles.serviceGroup}>Andre tjenester</h3>}
                        <ul className={styles.list}>
                            {group.services.map((service) => (
                                <li key={service.id} className={styles.service}>
                                    <div className={styles.serviceText}>
                                        <h3 className={styles.serviceName}>{service.name}</h3>
                                        {service.atCustomer && (
                                            <p className={styles.atCustomer}><CrystalIcon name="pinne"/> Vi kommer til deg</p>
                                        )}
                                        {(service.maxParticipants ?? 1) > 1 && (
                                            <p className={styles.atCustomer}><CrystalIcon name="stjerne"/> Kurs · maks {service.maxParticipants} deltakere</p>
                                        )}
                                        {service.description && <p className={styles.muted}>{service.description}</p>}
                                    </div>
                                    <div className={styles.serviceMeta}>
                                        <span className={styles.price}>{formatPrice(service.priceNok, service.priceType)}</span>
                                        <span className={styles.duration}>{service.durationMinutes} min</span>
                                        <NextLink
                                            href={preview ? "#forslag" : `/${business.slug}/bestill?tjeneste=${service.id}${source ? `&kilde=${source}` : ""}${tipsCode ? `&tips=${tipsCode}` : ""}`}
                                            className={styles.bookButton}
                                        >
                                            Bestill
                                        </NextLink>
                                    </div>
                                </li>
                            ))}
                        </ul>
                        </div>
                        ))}
                    </section>

                    <section className={styles.orderStaff}>
                        <h2 className={styles.sectionTitle}>Ansatte</h2>
                        <ul className={styles.staff}>
                            {business.employees.map((employee) => (
                                <li key={employee.id} className={styles.employee}>
                                    <span className={styles.initials} aria-hidden="true">
                                        {employee.name.charAt(0)}{employee.lastName.charAt(0)}
                                    </span>
                                    {employee.name} {employee.lastName}
                                </li>
                            ))}
                        </ul>
                    </section>

                    <section id="vurderinger" className={styles.orderReviews}>
                        <h2 className={styles.sectionTitle}>Vurderinger</h2>
                        {reviews.count === 0 && business.isDemo ? (
                            <>
                                <p className={styles.muted}>
                                    Slik ser vurderingene ut. Bare kunder som har vært hos deg, kan gi vurdering.
                                </p>
                                <ul className={styles.reviews}>
                                    {exampleReviewsFor(business.slug).map((review) => (
                                        <li key={review.name} className={styles.review}>
                                            <p className={styles.reviewHead}>
                                                <Stars value={review.stars}/> <strong>{review.name}</strong>
                                                <span className={styles.examplePill}>Eksempel</span>
                                            </p>
                                            <p>{review.comment}</p>
                                            {review.reply && (
                                                <p className={styles.reply}>
                                                    <strong>Svar fra {business.name}:</strong> {review.reply}
                                                </p>
                                            )}
                                        </li>
                                    ))}
                                </ul>
                            </>
                        ) : reviews.count === 0 ? (
                            <p className={styles.emptyBox}>
                                Ingen vurderinger ennå. Bare kunder som har vært her, kan gi vurdering, så alt du leser
                                på BESTI kommer fra ekte besøk.
                            </p>
                        ) : (
                            <ul className={styles.reviews}>
                                {reviews.reviews.map((review) => (
                                    <li key={review.id} className={styles.review}>
                                        <p className={styles.reviewHead}>
                                            <Stars value={review.stars}/> <strong>{review.customerName}</strong>
                                        </p>
                                        {review.comment && <p>{review.comment}</p>}
                                        {review.photoUrl && (
                                            <a href={review.photoUrl} target="_blank" rel="noopener noreferrer">
                                                {/* eslint-disable-next-line @next/next/no-img-element -- uploaded photo from the API */}
                                                <img src={review.photoUrl} alt={`Bilde fra ${review.customerName}`}
                                                     className={styles.reviewPhoto} loading="lazy"/>
                                            </a>
                                        )}
                                        {review.businessReply && (
                                            <p className={styles.reply}>
                                                <strong>Svar fra {business.name}:</strong> {review.businessReply}
                                            </p>
                                        )}
                                        {!me?.isBusiness && (
                                            <div className={styles.reviewActions}>
                                                <HelpfulButton reviewId={review.id} slug={business.slug} count={review.helpful}
                                                               marked={review.markedHelpful} loggedIn={customer !== null}/>
                                                {customer !== null ? (
                                                    <ReportButton kind="vurdering" targetId={review.id}/>
                                                ) : (
                                                    <NextLink href={`/logg-inn?neste=${encodeURIComponent(`/${business.slug}#vurderinger`)}`}
                                                              className={styles.reportLink}>
                                                        Rapporter
                                                    </NextLink>
                                                )}
                                            </div>
                                        )}
                                    </li>
                                ))}
                            </ul>
                        )}
                        {reviews.count > reviews.reviews.length && (
                            <p>
                                <NextLink href={`/${business.slug}?vurderinger=alle#vurderinger`} scroll={false}>
                                    Vis alle {reviews.count} vurderinger
                                </NextLink>
                            </p>
                        )}
                    </section>
                </div>

                <aside className={styles.side}>
                    <section className={`${styles.infoCard} ${styles.orderInfo}`}>
                        <h2 className={styles.cardTitle}>Kontakt</h2>
                        <address className={styles.contact}>
                            <span>{business.address}, {business.postalCode} {business.city}</span>
                            {/* The example page has a made-up address and phone: no directions and no call link */}
                            {!business.isDemo && (
                                <>
                                    <a
                                        href={`https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(`${business.address}, ${business.postalCode} ${business.city}`)}`}
                                        target="_blank"
                                        rel="noopener noreferrer"
                                    >
                                        Vis vei <CrystalIcon name="kompass"/>
                                    </a>
                                    {/* A page BESTI set up may not have a phone number yet */}
                                    {business.phoneNumber && <a href={`tel:${business.phoneNumber}`}>{business.phoneNumber}</a>}
                                </>
                            )}
                            {business.email && <a href={`mailto:${business.email}`}>{business.email}</a>}
                            {business.website && (
                                <a href={business.website} target="_blank" rel="noopener noreferrer nofollow">
                                    {business.website.replace(/^https?:\/\//, "").replace(/\/$/, "")}
                                </a>
                            )}
                        </address>
                        <div className={styles.cancel}><FreeCancelPill hours={business.freeCancelHours}/></div>
                    </section>
                    {business.loyaltyVisits && business.loyaltyReward && (
                        <div className={`${styles.loyalty} ${styles.orderLoyalty}`}>
                            <p className={styles.loyaltyTitle}>
                                <CrystalIcon name="stempelkort"/> Stempelkort: hvert {business.loyaltyVisits}. besøk gir
                                «{business.loyaltyReward}»
                            </p>
                            {myCard ? (
                                <>
                                    <StampCard stamps={myCard.stamps} visits={myCard.visits} small crystal/>
                                    <p className={styles.muted}>
                                        {myCard.rewardReady
                                            ? "Kortet er fullt! Si fra ved neste besøk, så får du belønningen."
                                            : `Du har ${myCard.stamps} av ${myCard.visits}. Bestill på BESTI, så kommer stemplene av seg selv.`}
                                    </p>
                                    {myCard.tipsCode && (
                                        <TipsShare businessSlug={business.slug} businessName={business.name}
                                                   code={myCard.tipsCode} friendStamps={myCard.friendStamps}/>
                                    )}
                                </>
                            ) : (
                                <p className={styles.muted}>Stemplene kommer av seg selv når du bestiller på BESTI og er innlogget.</p>
                            )}
                        </div>
                    )}
                    <section className={`${styles.infoCard} ${styles.orderHours}`}>
                        <h2 className={styles.cardTitle}>Åpningstider</h2>
                        {hoursList}
                    </section>
                    {mapUrl && (
                        <section className={styles.orderMap}>
                            <iframe
                                title={`Kart som viser ${business.name}`}
                                src={mapUrl}
                                className={styles.map}
                                loading="lazy"
                            />
                        </section>
                    )}
                </aside>
            </div>
            {/* "Flere frisører i Gjøvik": the local page, for customers comparing and for Google */}
            {!business.isDemo && !preview && (
                <p className={styles.localLink}>
                    <NextLink href={localPath(business.category, business.city)}>
                        Se alle: {localTitle(business.category, business.city)} →
                    </NextLink>
                </p>
            )}
            {business.isDemo && <DemoBar slug={business.slug}/>}
            {preview && <PreviewBar name={business.name}/>}
        </main>
    );
}