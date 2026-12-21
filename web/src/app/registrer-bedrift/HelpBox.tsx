import NextLink from "next/link";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import styles from "./page.module.css";

const MAIL = `mailto:post@bestiapp.no?${new URLSearchParams({
    subject: "Spørsmål om BESTI",
    body: "Hei!\n\nBedrift:\nSpørsmål:\n",
}).toString().replace(/\+/g, "%20")}`;

// "Skriv til oss": for owners who would rather ask first, or have BESTI set everything up
export default function HelpBox() {
    return (
        <aside className={styles.help}>
            <CrystalIcon name="stjerne"/>
            <div>
                <strong>Lurer du på noe?</strong>
                <span>Skriv til oss, så svarer vi samme dag. Vi kan også sette opp hele siden for dere.</span>
                <div className={styles.helpLinks}>
                    <a href={MAIL} className={styles.helpButton} data-umami-event="reg-skriv-til-oss">Skriv til oss</a>
                    <NextLink href="/for-bedrifter#vi-setter-opp" data-umami-event="reg-vi-setter-opp">Vi setter opp alt for dere</NextLink>
                </div>
            </div>
        </aside>
    );
}
