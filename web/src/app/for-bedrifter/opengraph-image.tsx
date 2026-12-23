import { ImageResponse } from "next/og";

// The picture when the page is shared in a DM, mail or post: the promise in short, in the BESTI colours
export const size = { width: 1200, height: 630 };
export const contentType = "image/png";
export const alt = "BESTI for bedrifter: 0 % provisjon, alt inkludert, gratis i oppstartsperioden";

export default function Image() {
    const chips = ["0 % provisjon", "Alt inkludert", "Gratis i oppstartsperioden"];
    return new ImageResponse(
        (
            <div style={{
                width: "100%", height: "100%", display: "flex", flexDirection: "column", justifyContent: "center",
                padding: "64px 88px", color: "#eef7f4", lineHeight: 1.1,
                backgroundColor: "#04101a",
                backgroundImage: "radial-gradient(60% 55% at 20% 15%, rgba(114, 214, 189, 0.5), transparent 70%), " +
                    "radial-gradient(50% 45% at 85% 10%, rgba(60, 200, 210, 0.32), transparent 70%), " +
                    "radial-gradient(60% 40% at 80% 100%, rgba(150, 128, 255, 0.28), transparent 70%), " +
                    "linear-gradient(180deg, #0f4b57 0%, #04101a 100%)",
            }}>
                <div style={{ display: "flex", fontSize: 30, letterSpacing: 6, color: "#9ff5dc" }}>BESTI FOR BEDRIFTER</div>
                <div style={{ display: "flex", marginTop: 26, fontSize: 76, fontWeight: 700, color: "#ffffff" }}>
                    Kundene bestiller selv.
                </div>
                <div style={{ display: "flex", fontSize: 76, fontWeight: 700, color: "#9ff5dc" }}>Dere gjør jobben.</div>
                <div style={{ display: "flex", marginTop: 44 }}>
                    {chips.map((chip) => (
                        <div key={chip} style={{
                            display: "flex", marginRight: 18, padding: "12px 28px", borderRadius: 999,
                            border: "3px solid rgba(166, 242, 221, 0.7)", backgroundColor: "rgba(114, 214, 189, 0.12)",
                            fontSize: 32, color: "#e6fff6",
                        }}>{chip}</div>
                    ))}
                </div>
                <div style={{ display: "flex", marginTop: "auto", fontSize: 30, color: "#c3dad3" }}>
                    Vi setter opp alt for dere · bestiapp.no/for-bedrifter
                </div>
            </div>
        ),
        size,
    );
}
