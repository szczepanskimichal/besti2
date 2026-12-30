using besti2.Domain.Enums;


namespace besti2.Domain.Entities;

public class Business
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;

    // The short page address, e.g. "klipp-og-stil-frisor-gjovik" (unique; an admin can change it, the old one then redirects, see BusinessSlugRedirect)
    public string Slug { get; set; } = null!;
    // 9 digits, optional (22.12): without it there is no "Verifisert bedrift" badge, BESTI approves the page as usual
    public string? OrgNumber { get; set; }
    public BusinessCategory Category { get; set; }

    // Public contact e-mail shown to customers (optional). The owner logs in with another, private address
    public string? Email { get; set; }
    public string PhoneNumber { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string PostalCode { get; set; } = null!;
    public string City { get; set; } = null!;
    public string? Description { get; set; }

    // The business's own website (optional), always starting with http:// or https://
    public string? Website { get; set; }

    // "Skriv en vurdering på Google": the business's own Google review link (optional, see GoogleReviewLink).
    // Shown to every customer after a visit, never only after good stars (Google forbids picking who is asked)
    public string? GoogleReviewUrl { get; set; }

    // Map position (WGS84), filled from the address; null when not found
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // "Hvor hørte du om BESTI?" from the sign-up form (optional); only BESTI sees it
    public string? ReferralSource { get; set; }

    // A new business is hidden from customers until the owner has confirmed the email
    public bool IsHidden { get; set; }

    // Set when BESTI approves the business; until then it stays hidden even with a confirmed e-mail
    public DateTime? ApprovedUtc { get; set; }

    // "Verifisert bedrift": the last time Brønnøysund said the org number is active (checked at sign-up,
    // at approval and then every week); null = not checked yet, or no longer active
    public DateTime? VerifiedUtc { get; set; }

    // The one-click approval link sent to BESTI (only the hash is stored)
    public string? ApprovalTokenHash { get; set; }

    // When the owner accepted the data processing agreement (databehandleravtale) at sign-up
    public DateTime? DataProcessingAcceptedUtc { get; set; }

    // Free cancellation until this many hours before a confirmed visit; 0 = any time before it starts
    public int FreeCancelHours { get; set; } = 24;

    // The only choices the business can pick in the panel
    public static readonly int[] FreeCancelOptions = [0, 2, 12, 24, 48];

    // "Velg bakgrunn for siden": the background behind «Tjenester» on the firm's page; null = BESTI Classic.
    // Only BESTI's own backgrounds (the web has the colours and pictures), never a free colour
    public string? PageTheme { get; set; }

    public static readonly string[] PageThemes = ["Rosa", "Is", "Gronn", "Eukalyptus", "Salvie", "Lin", "Fersken", "Solv"];

    // "Kalender på telefonen": the secret part of the address the owner's calendar app (Google, Apple, Outlook)
    // reads the bookings from; null = turned off. A new one makes the old address stop working
    public string? CalendarFeedToken { get; set; }

    // When the business signed up (businesses from before this was saved got their approval time)
    public DateTime CreatedUtc { get; set; }

    // "Ukerapport": a short e-mail every Monday with last week's numbers; the owner can turn it off
    public bool WeeklyReportOff { get; set; }

    // When the last Ukerapport was sent (one per week)
    public DateTime? WeeklyReportSentUtc { get; set; }

    // The owner pressed "Jeg vil være med" for SMS, earlier for BESTI Pro (so BESTI knows who to ask first)
    public DateTime? ProInterestUtc { get; set; }

    // "Stempelkort": every N-th visit gives the reward (null = no stamp card). Only visits booked with a
    // customer account and confirmed after LoyaltyStartUtc count (turning it on again starts from zero)
    public int? LoyaltyVisits { get; set; }
    public string? LoyaltyReward { get; set; }
    public DateTime? LoyaltyStartUtc { get; set; }

    // The choices in the panel
    public static readonly int[] LoyaltyOptions = [5, 6, 7, 8, 9, 10];

    // BESTI's own note about the business (admin only, never shown to the business or customers)
    public string? AdminNote { get; set; }

    // Closed by BESTI (fake business, complaints): hidden from customers, no new bookings, the panel still works.
    // IsHidden is true at the same time, so every customer page treats it like any hidden business
    public DateTime? SuspendedUtc { get; set; }
    public string? SuspendedReason { get; set; }

    // New online bookings are confirmed at once (false = the business presses "Bekreft" on each one)
    public bool AutoConfirm { get; set; }

    // BESTI's own example page (bestiapp.no/besti-demo-studio) for businesses that want to see BESTI before they sign up:
    // never in the search or the sitemap, and nobody can book there
    public bool IsDemo { get; set; }

    // "Vi setter opp alt for deg": BESTI made the page from the price list, and the owner takes it over with
    // the link sent to this e-mail (only the hash of the link is stored). All three are cleared once taken over
    public string? OwnerInviteEmail { get; set; }
    public string? OwnerInviteTokenHash { get; set; }
    public DateTime? OwnerInviteExpiresUtc { get; set; }

    // "Forslag til {Firma}": the secret part of the preview link bestiapp.no/{slug}?forhandsvis=..., so BESTI can show
    // the owner the ready page before anyone owns it. Kept as plain text (the admin copies the link again later);
    // it only opens a page that is hidden and has no owner, and never allows booking. Cleared once taken over
    public string? PreviewToken { get; set; }

    // "Anbefal BESTI til en kollega": this business's own code in the link /for-bedrifter?verv=CODE (made the first
    // time the owner opens Del), and the business whose link brought this one (set once, never to itself)
    public string? ReferralCode { get; set; }
    public Guid? ReferredByBusinessId { get; set; }

    public List<Employee> Employees { get; set; } = new();
    public List<Service> Services { get; set; } = new();
    public List<OpeningHours> OpeningHours { get; set; } = new();
    public List<BusinessImage> Images { get; set; } = new();
}