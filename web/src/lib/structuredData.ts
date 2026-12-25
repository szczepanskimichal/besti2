import type { BusinessDetails, Service } from "@/lib/types";
import { SITE_URL } from "@/lib/site";

// Our category -> the closest schema.org type; everything else is a plain LocalBusiness
const schemaTypes: Record<string, string> = {
    Frisor: "HairSalon",
    Barber: "HairSalon",
    Skjonnhet: "BeautySalon",
    Vipper: "BeautySalon",
    Negler: "NailSalon",
    Massasje: "HealthAndBeautyBusiness",
    Fotpleie: "HealthAndBeautyBusiness",
    Spa: "DaySpa",
    Tatovering: "TattooParlor",
    PersonligTrener: "ExerciseGym",
    Yoga: "ExerciseGym",
    Bilverksted: "AutoRepair",
    Dekkskift: "AutoRepair",
    EuKontroll: "AutoRepair",
    Bilpleie: "AutoWash",
    Trafikkskole: "DrivingSchool",
    Bygg: "GeneralContractor",
    Rorlegger: "Plumber",
    Elektriker: "Electrician",
    Maler: "HousePainter",
    Taktekker: "RoofingContractor",
    Laasesmed: "Locksmith",
    Rengjoring: "HomeAndConstructionBusiness",
    Flyttehjelp: "MovingCompany",
    Hage: "HomeAndConstructionBusiness",
    Dyrlege: "VeterinaryCare",
};

const dayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

type Reviews = { average: number | null; count: number };

// Price per unit as UN/CEFACT codes (hour, square metre, metre); a fixed price needs no unit
const unitCodes: Record<string, string> = { PerTime: "HUR", PerKvadratmeter: "MTK", "PerLøpendeMeter": "MTR" };

// One service from the price list as a schema.org offer, so Google can show the services and prices
function serviceOffer(service: Service): Record<string, unknown> {
    const priced = service.priceNok !== null && service.priceType !== "EtterAvtale";
    const unitCode = unitCodes[service.priceType];
    return {
        "@type": "Offer",
        itemOffered: { "@type": "Service", name: service.name, description: service.description ?? undefined },
        price: priced && !unitCode ? service.priceNok : undefined,
        priceCurrency: priced ? "NOK" : undefined,
        priceSpecification: priced && unitCode
            ? { "@type": "UnitPriceSpecification", price: service.priceNok, priceCurrency: "NOK", unitCode }
            : undefined,
    };
}

// The business page: name, address, phone, opening hours, map position and (from 3 reviews, same as on the page) stars
export function businessJsonLd(business: BusinessDetails, reviews: Reviews): Record<string, unknown> {
    const url = `${SITE_URL}/${business.slug}`;
    const image = business.gallery[0]?.url ?? business.logoUrl;
    return {
        "@context": "https://schema.org",
        "@type": schemaTypes[business.category] ?? "LocalBusiness",
        "@id": url,
        name: business.name,
        url,
        description: business.description ?? undefined,
        telephone: business.phoneNumber,
        email: business.email ?? undefined,
        image: image ? new URL(image, SITE_URL).href : undefined,
        address: {
            "@type": "PostalAddress",
            streetAddress: business.address,
            postalCode: business.postalCode,
            addressLocality: business.city,
            addressCountry: "NO",
        },
        geo: business.latitude !== null && business.longitude !== null
            ? { "@type": "GeoCoordinates", latitude: business.latitude, longitude: business.longitude }
            : undefined,
        openingHoursSpecification: business.openingHours.map((h) => ({
            "@type": "OpeningHoursSpecification",
            dayOfWeek: dayNames[h.dayOfWeek],
            opens: h.opensAt.slice(0, 5),
            closes: h.closesAt.slice(0, 5),
        })),
        sameAs: business.website ? [business.website] : undefined,
        hasOfferCatalog: business.services.length > 0
            ? {
                "@type": "OfferCatalog",
                name: "Tjenester og priser",
                itemListElement: business.services.slice(0, 50).map(serviceOffer),
            }
            : undefined,
        aggregateRating: reviews.average !== null && reviews.count >= 3
            ? { "@type": "AggregateRating", ratingValue: reviews.average, reviewCount: reviews.count, bestRating: 5, worstRating: 1 }
            : undefined,
    };
}

// The start page: who runs the site and its logo (the name and logo Google shows next to the results)
export const siteJsonLd: Record<string, unknown> = {
    "@context": "https://schema.org",
    "@graph": [
        {
            "@type": "Organization",
            "@id": `${SITE_URL}/#organisasjon`,
            name: "BESTI",
            // Other ways people write the name, so a search for any of them finds this site
            alternateName: ["BESTI app", "bestiapp", "bestiapp.no"],
            url: SITE_URL,
            logo: `${SITE_URL}/logo/besti-ikon-v3-512.png`,
            email: "post@bestiapp.no",
            description: "Norsk bookingapp for små bedrifter: egen bookingside, 0 % provisjon.",
            // Our own profiles: tells Google that these accounts and this site are the same brand
            sameAs: [
                "https://www.instagram.com/bestiapp.no/",
                "https://www.facebook.com/bestiapp.no",
                "https://www.youtube.com/@BESTIAPP",
                "https://no.pinterest.com/bestiapp/",
            ],
        },
        {
            "@type": "WebSite",
            "@id": `${SITE_URL}/#nettsted`,
            name: "BESTI",
            alternateName: ["BESTI app", "bestiapp"],
            url: SITE_URL,
            inLanguage: "nb-NO",
            publisher: { "@id": `${SITE_URL}/#organisasjon` },
        },
    ],
};
