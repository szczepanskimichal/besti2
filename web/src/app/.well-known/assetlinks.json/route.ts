// Digital Asset Links: proves to Android that the BESTI app in Google Play belongs to bestiapp.no.
// Without this file the app still opens, but shows a browser address bar on top.
// The fingerprints come from Google Play Console (Oppsett -> Appintegritet -> App-signering),
// set on the server in /opt/besti/.env as ANDROID_CERT_SHA256 (several = comma separated).
// They are public values (every app in the store shows them), not secrets.

export const dynamic = "force-dynamic";

// Must match packageId in android/twa-manifest.json
const PACKAGE_NAME = "no.bestiapp.app";

export function GET() {
    const fingerprints = (process.env.ANDROID_CERT_SHA256 ?? "")
        .split(",")
        .map(f => f.trim().toUpperCase())
        .filter(f => /^([0-9A-F]{2}:){31}[0-9A-F]{2}$/.test(f));

    const body = fingerprints.length === 0 ? [] : [{
        relation: ["delegate_permission/common.handle_all_urls"],
        target: {
            namespace: "android_app",
            package_name: PACKAGE_NAME,
            sha256_cert_fingerprints: fingerprints,
        },
    }];

    return Response.json(body, {
        headers: {"Cache-Control": "public, max-age=3600"},
    });
}
