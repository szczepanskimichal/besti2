import { readFile } from "node:fs/promises";
import { join } from "node:path";
import { ImageResponse } from "next/og";
import { getToken } from "@/lib/auth";
import { formatDate } from "@/lib/format";
import { MAX_TIMES, loadStory, parseDay } from "../storyData";

// The story picture itself (top and bottom kept clear of the Instagram buttons), 1080x1920 PNG in the BESTI colours: "Ledig i dag", the free times, the business name,
// the short link and the QR code. The panel page shows it and offers it as a download
// The brand fonts (design rule: Syne 700 for headings and numbers, Inter for sentences), read once from public/fonts
let fonts: Promise<{ name: string; data: Buffer; weight: 400 | 600 | 700; style: "normal" }[]> | null = null;
function loadFonts() {
    fonts ??= Promise.all([
        ["Syne", "Syne-Bold.ttf", 700],
        ["Inter", "Inter-Regular.ttf", 400],
        ["Inter", "Inter-SemiBold.ttf", 600],
    ].map(async ([name, file, weight]) => ({
        name: name as string,
        data: await readFile(join(process.cwd(), "public", "fonts", file as string)),
        weight: weight as 400 | 600 | 700,
        style: "normal" as const,
    })));
    return fonts;
}

const SYNE = "Syne";
const INTER = "Inter";

export async function GET(request: Request) {
    const token = await getToken();
    if (!token) {
        return new Response("Logg inn først", { status: 401 });
    }
    const url = new URL(request.url);
    const story = await loadStory(token, url.searchParams.get("tjeneste") ?? undefined,
        parseDay(url.searchParams.get("dag") ?? undefined));
    if (!story?.data) {
        return new Response("Fant ikke tjenesten", { status: 404 });
    }
    const { business, service, day, date, times, link, qr } = story.data;
    const shown = times.slice(0, MAX_TIMES);
    const more = times.length - shown.length;
    const title = day === "imorgen" ? "Ledig i morgen" : "Ledig i dag";
    const weekday = formatDate(`${date}T12:00:00Z`);

    const image = new ImageResponse(
        (
            <div style={{
                width: "100%", height: "100%", display: "flex", flexDirection: "column", alignItems: "center",
                padding: "190px 70px 170px", color: "#eef7f4", lineHeight: 1.15, fontFamily: INTER,
                backgroundColor: "#04101a",
                backgroundImage: "radial-gradient(70% 40% at 20% 8%, rgba(114, 214, 189, 0.55), transparent 70%), " +
                    "radial-gradient(60% 35% at 85% 18%, rgba(60, 200, 210, 0.35), transparent 70%), " +
                    "radial-gradient(80% 30% at 50% 100%, rgba(150, 128, 255, 0.30), transparent 70%), " +
                    "linear-gradient(180deg, #0f4b57 0%, #04101a 55%, #04101a 100%)",
            }}>
                <div style={{ display: "flex", flexShrink: 0, fontSize: 38, letterSpacing: 8, color: "#9ff5dc", textAlign: "center", fontFamily: SYNE, fontWeight: 700 }}>
                    {business.name.toUpperCase()}
                </div>
                <div style={{
                    display: "flex", flexShrink: 0, marginTop: 36, fontSize: 120, fontWeight: 700, letterSpacing: -2, color: "#ffffff", fontFamily: SYNE,
                    textShadow: "0 0 40px rgba(61, 255, 176, 0.65)",
                }}>
                    {title}
                </div>
                <div style={{ display: "flex", flexShrink: 0, marginTop: 18, fontSize: 46, color: "#c3dad3" }}>{weekday}</div>
                <div style={{
                    display: "flex", flexShrink: 0, marginTop: 36, padding: "12px 36px", borderRadius: 999,
                    border: "3px solid rgba(166, 242, 221, 0.6)", fontSize: 42, color: "#e6fff6",
                }}>
                    {`${service.name} · ${service.durationMinutes} min`}
                </div>

                {shown.length > 0 ? (
                    <div style={{
                        display: "flex", flexShrink: 0, flexWrap: "wrap", justifyContent: "center", marginTop: 60, width: 940,
                    }}>
                        {shown.map((time) => (
                            <div key={time} style={{
                                display: "flex", justifyContent: "center", width: 270, margin: "0 17px 30px",
                                padding: "16px 0", borderRadius: 28, border: "5px solid #b8ffe9",
                                backgroundColor: "rgba(4, 18, 24, 0.85)",
                                boxShadow: "0 0 30px rgba(114, 214, 189, 0.7)",
                                fontSize: 66, color: "#9ff5dc", fontFamily: SYNE, fontWeight: 700,
                            }}>
                                {time}
                            </div>
                        ))}
                    </div>
                ) : (
                    <div style={{ display: "flex", flexShrink: 0, marginTop: 90, fontSize: 60 }}>Alt er booket</div>
                )}
                {more > 0 && (
                    <div style={{ display: "flex", flexShrink: 0, fontSize: 40, color: "#c3dad3" }}>
                        {`+ ${more} ${more === 1 ? "tid" : "tider"} til`}
                    </div>
                )}

                <div style={{ display: "flex", flexShrink: 0, flexDirection: "column", alignItems: "center", marginTop: "auto" }}>
                    <div style={{
                        display: "flex", padding: 18, borderRadius: 30, backgroundColor: "#ffffff",
                        boxShadow: "0 0 36px rgba(114, 214, 189, 0.8)",
                    }}>
                        {/* eslint-disable-next-line @next/next/no-img-element -- drawn into the PNG, not a web page */}
                        <img src={qr} width={210} height={210} alt=""/>
                    </div>
                    <div style={{ display: "flex", marginTop: 30, fontSize: 40, color: "#c3dad3" }}>Bestill her:</div>
                    <div style={{ display: "flex", marginTop: 6, fontSize: link.length > 34 ? 40 : 48, color: "#ffffff", fontWeight: 600 }}>
                        {link}
                    </div>
                    <div style={{ display: "flex", marginTop: 18, fontSize: 32, color: "#9ff5dc", fontFamily: SYNE, fontWeight: 700 }}>
                        Bestill med din BESTI
                    </div>
                </div>
            </div>
        ),
        { width: 1080, height: 1920, fonts: await loadFonts() },
    );
    // Free times change all day: never keep an old picture
    image.headers.set("Cache-Control", "private, no-store");
    return image;
}
