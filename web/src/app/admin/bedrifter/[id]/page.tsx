import type { Metadata } from "next";
import Link from "next/link";
import { notFound } from "next/navigation";
import { getAdminBusiness, getAdminBusinessMedia, getAdminReasons } from "@/lib/api";
import { getToken } from "@/lib/auth";
import { getCategoryLabel } from "@/lib/categories";
import { formatDate, formatDateTime } from "@/lib/format";
import SubmitButton from "@/components/SubmitButton/SubmitButton";
import CrystalIcon from "@/components/CrystalIcon/CrystalIcon";
import RegistryName from "@/components/RegistryName/RegistryName";
import { adminPageThemeAction, adminSlugAction, decideAction, deleteUnclaimedAction, inviteOwnerAction, noteAction, previewLinkAction, suspendAction } from "../../actions";
import CopyButton from "@/components/CopyButton/CopyButton";
import { SITE_URL } from "@/lib/site";
import NoteForm from "./NoteForm";
import AdminMediaCard from "./AdminMediaCard";
import styles from "../../admin.module.css";
import GlassSelect from "@/components/GlassSelect/GlassSelect";
import { pageThemes } from "@/lib/pageThemes";

export const metadata: Metadata = { title: "Bedrift" };

type AdminBusinessPageProps = {
    params: Promise<{ id: string }>;
    searchParams: Promise<{ avvis?: string; lagret?: string; godkjent?: string; feil?: string; endret?: string; steng?: string; "satt-opp"?: string; sendt?: string; slett?: string; bilde?: string; bakgrunn?: string; adresse?: string }>;
};

// One business: contact details for a call, what is missing in "Kom i gang", and BESTI's own note
export default async function AdminBusinessPage({ params, searchParams }: AdminBusinessPageProps) {
    const { id } = await params;
    const query = await searchParams;
    const token = await getToken();
    const [details, reasons] = token && /^[0-9a-f-]{36}$/i.test(id)
        ? await Promise.all([getAdminBusiness(token, id), getAdminReasons(token)])
        : [null, null];
    if (!details || !reasons) {
        notFound();
    }
    const business = details.business;
    const waiting = business.status === "Venter";
    const unclaimed = business.status === "UtenEier";
    // Logo, photos and description BESTI can still fill in (only for a page nobody owns)
    const media = unclaimed && token ? await getAdminBusinessMedia(token, id) : null;

    return (
        <>
            <Link href="/admin/bedrifter" className={styles.back}>← Alle bedrifter</Link>
            <h1 className={styles.title}>{business.name}</h1>
            <p className={styles.muted}>
                {getCategoryLabel(business.category)} · {business.city} · {business.status === "Synlig"
                    ? <Link href={`/${business.slug}`}>bestiapp.no/{business.slug}</Link>
                    : unclaimed ? "Venter på eier" : business.status}
            </p>
            {query.lagret && <p className={styles.notice} role="status">Notatet er lagret.</p>}
            {query.bakgrunn && <p className={styles.notice} role="status">Bakgrunnen er lagret.</p>}
            {query.adresse && <p className={styles.notice} role="status">Adressen er endret. Den gamle adressen sender videre til den nye.</p>}
            {query.godkjent && <p className={styles.notice} role="status">Godkjent! Eieren har fått e-post.</p>}
            {query.endret && <p className={styles.notice} role="status">Lagret. Eieren har fått beskjed.</p>}
            {query["satt-opp"] && <p className={styles.notice} role="status">Bedriften er satt opp. Send lenken til eieren når dere har snakket sammen.</p>}
            {query.sendt && <p className={styles.notice} role="status">Lenken er sendt til eieren.</p>}
            {query.feil && <p className={styles.error} role="alert">{query.feil}</p>}
            {details.suspendedUtc && (
                <p className={styles.error} role="status">
                    Stengt av BESTI {formatDate(details.suspendedUtc)}: {details.suspendedReason}
                </p>
            )}

            {waiting && (
                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>Venter på godkjenning</h2>
                    {query.avvis ? (
                        <>
                            <p>
                                Avvis betyr at registreringen og kontoen slettes, og eieren får e-post om det.
                                Det kan ikke angres. Bruk det bare når personen ikke representerer bedriften.
                            </p>
                            <div className={styles.actions}>
                                <form action={decideAction}>
                                    <input type="hidden" name="id" value={business.id}/>
                                    <input type="hidden" name="decision" value="avvis"/>
                                    <SubmitButton className={styles.dangerButton} pendingText="Avviser …">Ja, avvis og slett</SubmitButton>
                                </form>
                                <Link href={`/admin/bedrifter/${business.id}`} className={styles.secondaryButton}>Avbryt</Link>
                            </div>
                        </>
                    ) : (
                        <div className={styles.actions}>
                            <form action={decideAction}>
                                <input type="hidden" name="id" value={business.id}/>
                                <input type="hidden" name="decision" value="godkjenn"/>
                                <SubmitButton className={styles.primaryButton} pendingText="Godkjenner …">Godkjenn</SubmitButton>
                            </form>
                            <Link href={`/admin/bedrifter/${business.id}?avvis=1`} className={styles.dangerButton}>Avvis …</Link>
                        </div>
                    )}
                </section>
            )}

            {media && <AdminMediaCard id={business.id} media={media} saved={query.bilde}/>}

            {unclaimed && (
                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>Forhåndsvisning</h2>
                    {details.previewToken ? (
                        <>
                            <p className={styles.muted}>
                                Send lenken til bedriften (DM eller e-post), så ser de sin egen side med banneret
                                «Forslag til {business.name} fra BESTI». Ingen kan bestille der, og Google ser den ikke.
                                Lenken slutter å virke når eieren tar over siden.
                            </p>
                            <p className={styles.previewLink}>
                                <a href={`${SITE_URL}/${business.slug}?forhandsvis=${details.previewToken}`} target="_blank"
                                   rel="noopener noreferrer">{`${SITE_URL}/${business.slug}?forhandsvis=${details.previewToken}`}</a>
                            </p>
                            <CopyButton text={`${SITE_URL}/${business.slug}?forhandsvis=${details.previewToken}`}
                                        label="Kopier lenken" className={styles.primaryButton}/>
                        </>
                    ) : (
                        <form action={previewLinkAction}>
                            <input type="hidden" name="id" value={business.id}/>
                            <p className={styles.muted}>Lag en lenke bedriften kan åpne for å se siden før de tar den over.</p>
                            <SubmitButton className={styles.primaryButton} pendingText="Lager …">Lag forhåndsvisningslenke</SubmitButton>
                        </form>
                    )}
                </section>
            )}

            {unclaimed && (
                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>Eier</h2>
                    <p>
                        {details.ownerInviteEmail && details.ownerInviteExpiresUtc
                            ? <>Lenken er sendt til <strong>{details.ownerInviteEmail}</strong> og virker til {formatDate(details.ownerInviteExpiresUtc)}. Send en ny lenke om den er borte.</>
                            : "Ingen eier ennå. Siden er skjult til eieren har valgt passord."}
                    </p>
                    <p className={styles.muted}>
                        Eieren får e-post med lenken, ser tjenestene, velger passord og godtar vilkårene. Da blir siden synlig.
                        Bruk en e-post som ikke har en BESTI-konto fra før.
                    </p>
                    <form action={inviteOwnerAction} className={styles.inviteForm}>
                        <input type="hidden" name="id" value={business.id}/>
                        <label className={styles.srOnly} htmlFor="eier-epost">Eierens e-post</label>
                        <input id="eier-epost" name="email" type="email" required maxLength={250}
                               defaultValue={details.ownerInviteEmail ?? ""} placeholder="eier@salong.no"
                               className={styles.searchInput}/>
                        <SubmitButton className={styles.primaryButton} pendingText="Sender …">
                            {details.ownerInviteEmail ? "Send ny lenke" : "Send lenken"}
                        </SubmitButton>
                    </form>
                    <h3 className={`${styles.cardTitle} ${styles.sectionGap}`}>Slett siden</h3>
                    {query.slett ? (
                        <div className={styles.actions}>
                            <p>Siden og tjenestene slettes. Det kan ikke angres.</p>
                            <form action={deleteUnclaimedAction}>
                                <input type="hidden" name="id" value={business.id}/>
                                <SubmitButton className={styles.dangerButton} pendingText="Sletter …">Ja, slett siden</SubmitButton>
                            </form>
                            <Link href={`/admin/bedrifter/${business.id}`} className={styles.secondaryButton}>Avbryt</Link>
                        </div>
                    ) : (
                        <p className={styles.muted}>
                            Feil i oppsettet, eller salongen vil ikke likevel?{" "}
                            <Link href={`/admin/bedrifter/${business.id}?slett=1`}>Slett siden …</Link>
                        </p>
                    )}
                </section>
            )}

            <div className={styles.columns}>
                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>Kontakt</h2>
                    <dl className={styles.details}>
                        <dt>Innlogging</dt>
                        <dd>{business.ownerEmail ? <a href={`mailto:${business.ownerEmail}`}>{business.ownerEmail}</a> : "–"}</dd>
                        <dt>Telefon</dt>
                        <dd><a href={`tel:${business.phoneNumber}`}>{business.phoneNumber}</a></dd>
                        <dt>E-post til kunder</dt>
                        <dd>{details.publicEmail ?? "–"}</dd>
                        <dt>Nettside</dt>
                        <dd>{details.website ? <a href={details.website} rel="noopener noreferrer" target="_blank">{details.website}</a> : "–"}</dd>
                        <dt>Adresse</dt>
                        <dd>{details.address}, {details.postalCode} {business.city}</dd>
                        <dt>Org.nr.</dt>
                        <dd>
                            {details.orgNumber ? (
                                <a href={`https://virksomhet.brreg.no/nb/oppslag/enheter/${details.orgNumber}`}
                                   rel="noopener noreferrer" target="_blank">{details.orgNumber}</a>
                            ) : "Uten org.nr. (ingen merke)"}
                            {business.verified ? " · Verifisert" : ""}
                        </dd>
                        <dt>Brønnøysund</dt>
                        <dd>{details.orgNumber ? <RegistryName orgNumber={details.orgNumber} name={business.name}/> : "–"}</dd>
                        <dt>Hørte om BESTI</dt>
                        <dd>{details.referralSource ?? "Ikke oppgitt"}</dd>
                        <dt>Anbefalt av</dt>
                        <dd>
                            {details.referredById && details.referredByName
                                ? <Link href={`/admin/bedrifter/${details.referredById}`}>{details.referredByName}</Link>
                                : "Ingen"}
                        </dd>
                        <dt>Har anbefalt</dt>
                        <dd>{details.referredCount === 1 ? "1 bedrift" : `${details.referredCount} bedrifter`}</dd>
                    </dl>
                </section>

                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>Status</h2>
                    <dl className={styles.details}>
                        <dt>Registrert</dt>
                        <dd>{formatDate(business.createdUtc)}</dd>
                        <dt>Godkjent</dt>
                        <dd>{details.approvedUtc ? formatDate(details.approvedUtc) : "–"}</dd>
                        <dt>Siste bestilling laget</dt>
                        <dd>{details.lastBookingCreatedUtc ? formatDate(details.lastBookingCreatedUtc) : "Ingen ennå"}</dd>
                        <dt>Bestillinger (30 d)</dt>
                        <dd>{business.bookingsLast30Days}, {business.upcoming} kommende</dd>
                        <dt>Vurderinger</dt>
                        <dd>{details.reviewCount}{business.averageStars !== null && <>, snitt {business.averageStars.toString().replace(".", ",")} <CrystalIcon name="stjerne"/></>}</dd>
                        <dt>Ukerapport</dt>
                        <dd>{details.weeklyReportOn ? "På" : "Slått av"}</dd>
                        <dt>SMS</dt>
                        <dd>{business.proInterest ? "Vil ha SMS" : "–"}</dd>
                    </dl>
                    <h3 className={styles.cardTitle}>Kom i gang ({business.setupDone}/{business.setupTotal})</h3>
                    <ul className={styles.setup}>
                        {details.setup.map((step) => (
                            <li key={step.title}>
                                <span aria-hidden="true" className={step.done ? `${styles.setupMark} ${styles.setupDone}` : styles.setupMark}>{step.done ? "✓" : ""}</span> {step.title}
                                <span className={styles.srOnly}>{step.done ? " (ferdig)" : " (mangler)"}</span>
                            </li>
                        ))}
                    </ul>
                </section>
            </div>

            {/* "Adresse til siden": a shorter address on request; old links, QR codes and Google keep working */}
            <section className={styles.card}>
                <h2 className={styles.cardTitle}>Adresse til siden</h2>
                <form action={adminSlugAction} className={styles.reasonForm}>
                    <input type="hidden" name="id" value={business.id}/>
                    <label className={styles.slugField}>
                        <span>bestiapp.no/</span>
                        <input name="slug" defaultValue={business.slug} required maxLength={80} pattern="[a-z0-9]+(-[a-z0-9]+)*"
                               autoCapitalize="none" autoCorrect="off" spellCheck={false} aria-label="Adresse til siden"/>
                    </label>
                    <SubmitButton className={styles.secondaryButton} pendingText="Lagrer …">Lagre adresse</SubmitButton>
                </form>
                <p className={styles.muted}>Bare a-z, tall og bindestrek. Den gamle adressen sender alltid videre til den nye.</p>
            </section>

            {/* "Velg bakgrunn for siden" when the firm asks us; works on pages the firm already owns too */}
            <section className={styles.card}>
                <h2 className={styles.cardTitle}>Bakgrunn for siden</h2>
                <form action={adminPageThemeAction} className={styles.reasonForm}>
                    <input type="hidden" name="id" value={business.id}/>
                    <GlassSelect name="theme" defaultValue={details.pageTheme ?? ""} overlay className={styles.select}
                                 ariaLabel="Bakgrunn" options={pageThemes.map((t) => ({ value: t.value, label: `BESTI ${t.label}` }))}/>
                    <SubmitButton className={styles.secondaryButton} pendingText="Lagrer …">Lagre bakgrunn</SubmitButton>
                </form>
            </section>

            <section className={styles.card}>
                <h2 className={styles.cardTitle}>Notat (bare for BESTI)</h2>
                <NoteForm id={business.id} note={details.adminNote ?? ""} action={noteAction}/>
            </section>

            {(business.status === "Synlig" || business.status === "Stengt") && (
                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>{business.status === "Stengt" ? "Åpne siden igjen" : "Steng siden"}</h2>
                    {business.status === "Stengt" ? (
                        <form action={suspendAction} className={styles.reasonForm}>
                            <input type="hidden" name="id" value={business.id}/>
                            <input type="hidden" name="open" value="1"/>
                            <SubmitButton className={styles.primaryButton} pendingText="Åpner …">Åpne igjen</SubmitButton>
                        </form>
                    ) : query.steng ? (
                        <>
                            <p>
                                Kundene finner ikke siden og kan ikke bestille nye timer. Timer som allerede er
                                bestilt, gjelder fortsatt ({business.upcoming} kommende). Eieren får e-post med grunnen
                                og kan bruke panelet som før. Det kan angres med «Åpne igjen».
                            </p>
                            <form action={suspendAction} className={styles.reasonForm}>
                                <input type="hidden" name="id" value={business.id}/>
                                <label className={styles.srOnly} htmlFor="steng-grunn">Grunn</label>
                                <GlassSelect id="steng-grunn" name="reason" required placeholder="Velg grunn …" overlay className={styles.select}
                                             options={reasons.suspend.map((reason) => ({ value: reason, label: reason }))}/>
                                <SubmitButton className={styles.dangerButton} pendingText="Stenger …">Steng siden</SubmitButton>
                                <Link href={`/admin/bedrifter/${business.id}`} className={styles.secondaryButton}>Avbryt</Link>
                            </form>
                        </>
                    ) : (
                        <>
                            <p className={styles.muted}>For falske bedrifter, mange klager, eller når eieren ber om det.</p>
                            <Link href={`/admin/bedrifter/${business.id}?steng=1`} className={styles.dangerButton}>Steng siden …</Link>
                        </>
                    )}
                </section>
            )}

            {details.log && details.log.length > 0 && (
                <section className={styles.card}>
                    <h2 className={styles.cardTitle}>Logg</h2>
                    <ul className={styles.log}>
                        {details.log.map((entry) => (
                            <li key={`${entry.createdUtc}-${entry.text}`}>
                                <span>{entry.text}</span>
                                <span className={styles.muted}>{formatDateTime(entry.createdUtc)} · {entry.adminEmail}</span>
                            </li>
                        ))}
                    </ul>
                </section>
            )}
        </>
    );
}
