"use client";
import { useActionState, useEffect, useRef, useState, type ChangeEvent } from "react";
import type { BookingChat as Chat } from "@/lib/types";
import type { FormState } from "@/lib/formState";
import { MaxSendBytes, shrinkImage } from "@/app/panel/profil/LogoUploadForm";
import LiveRefresh from "./LiveRefresh";
import ReportButton from "@/components/Report/ReportButton";
import styles from "./BookingChat.module.css";

const TIME = new Intl.DateTimeFormat("nb-NO", { hour: "2-digit", minute: "2-digit", timeZone: "Europe/Oslo" });
const DAY = new Intl.DateTimeFormat("nb-NO", { day: "numeric", month: "long", timeZone: "Europe/Oslo" });

function when(iso: string): string {
    const date = new Date(iso);
    const today = DAY.format(new Date());
    const day = DAY.format(date);
    return day === today ? TIME.format(date) : `${day} ${TIME.format(date)}`;
}

// "Meldinger" on one visit, the same for the customer and the business: own messages aurora green on the
// right, the other side BESTI blue on the left (like the BESTI-chat). Ready lines send with one tap,
// one photo per message (shrunk in the browser first)
export default function BookingChat({ chat, otherName, action, side = "me" }: {
    chat: Chat;
    otherName: string;
    action: (previous: FormState, formData: FormData) => Promise<FormState>;
    // Who is looking: the customer (Min BESTI) or the business (panel), for "Rapporter"
    side?: "me" | "panel";
}) {
    const formRef = useRef<HTMLFormElement>(null);
    const listRef = useRef<HTMLUListElement>(null);
    const [photoName, setPhotoName] = useState("");
    const [tooBig, setTooBig] = useState(false);
    const [preparing, setPreparing] = useState(false);
    // Sent: empty the form for the next message (on an error the typed text stays)
    const [state, formAction, pending] = useActionState<FormState, FormData>(async (previous, formData) => {
        const result = await action(previous, formData);
        if (!result.error) {
            formRef.current?.reset();
            setPhotoName("");
            setTooBig(false);
        }
        return result;
    }, {});

    // New messages: scroll to the newest one
    useEffect(() => {
        listRef.current?.scrollTo({ top: listRef.current.scrollHeight });
    }, [chat.messages.length]);

    async function handlePhoto(event: ChangeEvent<HTMLInputElement>) {
        const input = event.currentTarget;
        const file = input.files?.[0];
        setPhotoName(file?.name ?? "");
        if (!file) {
            setTooBig(false);
            return;
        }
        setPreparing(true);
        try {
            const smaller = await shrinkImage(file);
            const transfer = new DataTransfer();
            transfer.items.add(smaller);
            input.files = transfer.files;
        } catch {
            // The browser could not read it; send the original and let the API answer
        } finally {
            setPreparing(false);
            setTooBig((input.files?.[0]?.size ?? 0) > MaxSendBytes);
        }
    }

    const lastMine = chat.messages.findLast((m) => m.mine);

    return (
        <section className={styles.chat} aria-label="Meldinger">
            {chat.open && <LiveRefresh/>}
            {chat.messages.length === 0 ? (
                <p className={styles.empty}>
                    Ingen meldinger ennå. Skriv hvis du blir forsinket, vil flytte timen eller vil vise et bilde av
                    hva du ønsker.
                </p>
            ) : (
                <ul className={styles.lines} ref={listRef}>
                    {chat.messages.map((m) => (
                        <li key={m.id} className={m.mine ? `${styles.row} ${styles.rowMine}` : styles.row}>
                            <div className={m.mine ? `${styles.bubble} ${styles.mine}` : styles.bubble}>
                                {!m.mine && <span className={styles.name}>{otherName}</span>}
                                {m.photoUrl && (
                                    <a href={m.photoUrl} target="_blank" rel="noopener noreferrer">
                                        {/* eslint-disable-next-line @next/next/no-img-element -- photo from the image storage, already WebP */}
                                        <img src={m.photoUrl} alt="Bilde i meldingen" className={styles.photo}/>
                                    </a>
                                )}
                                {m.text && <span className={styles.text}>{m.text}</span>}
                                <span className={styles.time}>
                                    {when(m.createdUtc)}
                                    {m === lastMine && m.read && " · Sett"}
                                </span>
                            </div>
                            {!m.mine && <ReportButton kind="melding" targetId={m.id} side={side} className={styles.report}/>}
                        </li>
                    ))}
                </ul>
            )}

            {chat.open ? (
                <form ref={formRef} action={formAction} className={styles.form} onSubmit={(event) => {
                    // The send button with nothing typed and no photo: nothing to send (a ready line always has text)
                    const form = event.currentTarget;
                    const quick = (event.nativeEvent as SubmitEvent).submitter?.getAttribute("name") === "quick";
                    const text = (form.elements.namedItem("text") as HTMLTextAreaElement).value.trim();
                    const photo = (form.elements.namedItem("photo") as HTMLInputElement).files?.length;
                    if (!quick && !text && !photo) event.preventDefault();
                }}>
                    <input type="hidden" name="bookingId" value={chat.bookingId}/>
                    <div className={styles.quick} aria-label="Raske svar">
                        {chat.quickReplies.map((line) => (
                            <button key={line} type="submit" name="quick" value={line} className={styles.chip}
                                    disabled={pending || preparing}>
                                {line}
                            </button>
                        ))}
                    </div>
                    {state.error && <p className={styles.error} role="alert">{state.error}</p>}
                    {tooBig && <p className={styles.error} role="alert">Bildet er for stort. Velg et mindre bilde.</p>}
                    <div className={styles.input}>
                        <label className={styles.photoButton} aria-label="Legg ved bilde" title="Legg ved bilde">
                            <input type="file" name="photo" accept="image/png,image/jpeg,image/webp"
                                   onChange={handlePhoto} className={styles.fileInput}/>
                            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor"
                                 strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                                <rect x="3" y="5" width="18" height="15" rx="3"/>
                                <circle cx="9" cy="11" r="2"/>
                                <path d="m21 17-5-5-8 8"/>
                            </svg>
                        </label>
                        <textarea name="text" aria-label="Skriv en melding" rows={1} maxLength={500}
                                  placeholder="Skriv en melding…" defaultValue={state.values?.text ?? ""}/>
                        <button type="submit" className={styles.send} aria-label="Send"
                                disabled={pending || preparing || tooBig}>
                            <svg viewBox="0 0 24 24" width="20" height="20" fill="currentColor" aria-hidden="true">
                                <path d="M3 20.5 21 12 3 3.5 3 10l12 2-12 2z"/>
                            </svg>
                        </button>
                    </div>
                    {photoName && <p className={styles.fileName}>Bilde: {photoName}</p>}
                </form>
            ) : (
                <p className={styles.closed}>
                    {chat.closedReason === "avlyst"
                        ? "Timen er avlyst, så du kan ikke sende flere meldinger her."
                        : "Meldingene stenger 7 dager etter timen. Du kan fortsatt lese dem."}
                </p>
            )}
        </section>
    );
}
