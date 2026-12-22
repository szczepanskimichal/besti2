import type { Metadata, Viewport } from "next";
import { Inter, Montserrat, Syne } from "next/font/google";
import "./globals.css";
import Header from "../components/Header/Header";
import Footer from "../components/Footer/Footer";
import { ALLOW_INDEXING, SITE_URL } from "@/lib/site";
import Aurora from "../components/Aurora/Aurora";
import Analytics from "../components/Analytics/Analytics";
import IntroSplash, { INTRO_SCRIPT } from "../components/IntroSplash/IntroSplash";

// Syne bold for almost all text (Ada's final design, 2026-10-30)
const syne = Syne({
    subsets: ["latin", "latin-ext"],
    weight: ["700"],
    variable: "--font-syne",
    display: "swap",
});

// Small print where Syne is hard to read: times and weekdays in the calendar, option descriptions
const inter = Inter({
    subsets: ["latin", "latin-ext"],
    weight: ["400", "500", "600"],
    variable: "--font-inter",
    display: "swap",
});

// Only for the BESTI word next to the logo and in the intro (Ada 2026-11-04)
const montserrat = Montserrat({
    subsets: ["latin"],
    weight: ["700"],
    variable: "--font-logo",
    display: "swap",
});

export const metadata: Metadata = {
    // Full addresses for links shared on Facebook, Messenger etc.
    metadataBase: new URL(SITE_URL),
    title: {
        default: "BESTI – booking på nett",
        template: "%s | BESTI",
    },
    description: "BESTI – booking på nett. Finn frisører, håndverkere og andre lokale bedrifter i Norge, se ledige tider og bestill time på nett.",
    openGraph: { siteName: "BESTI – booking på nett", locale: "nb_NO", type: "website" },
    // Not in Google yet (see ALLOW_INDEXING); pages with their own robots setting keep it
    robots: ALLOW_INDEXING ? undefined : { index: false, follow: false },
};

// Colour of the phone's status bar, same as the night sky
export const viewport: Viewport = {
    themeColor: "#04101a",
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
    return (
        // suppressHydrationWarning: INTRO_SCRIPT sets data-intro on <html> before React starts
        <html lang="nb" className={`${syne.variable} ${inter.variable} ${montserrat.variable}`} suppressHydrationWarning>
        <head>
            <script dangerouslySetInnerHTML={{ __html: INTRO_SCRIPT }}/>
        </head>
        <body>
        <IntroSplash/>
        <Aurora />
        <Header />
        {children}
        <Footer/>
        <Analytics/>
        </body>
        </html>
    );
}