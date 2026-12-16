import { NextResponse, type NextRequest } from "next/server";
import { TOKEN_COOKIE } from "@/lib/auth";

// Runs before every /panel page: without the login cookie, go straight to the login page
export function proxy(request: NextRequest) {
    if (!request.cookies.has(TOKEN_COOKIE)) {
        // Back to the same panel page after logging in (e.g. a link to "Meldinger" from an e-mail)
        const login = new URL("/logg-inn", request.url);
        login.searchParams.set("neste", request.nextUrl.pathname + request.nextUrl.search);
        return NextResponse.redirect(login);
    }

    return NextResponse.next();
}

// Only /panel and everything under it
export const config = {
    matcher: ["/panel/:path*"],
};
