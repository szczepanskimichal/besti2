namespace besti2.Application.Accounts;

// "Last ned mine data" (GDPR art. 15 and 20): everything BESTI keeps about one customer, as one file
public record MyDataExport(
    DateTime ExportedUtc,
    ExportAccount Account,
    IReadOnlyList<ExportBooking> Bookings,
    IReadOnlyList<ExportReview> Reviews,
    IReadOnlyList<ExportNotification> Notifications,
    IReadOnlyList<ExportFavorite> Favorites,
    IReadOnlyList<ExportLoyaltyReward> LoyaltyRewards,
    IReadOnlyList<ExportWaitlistEntry> Waitlist,
    IReadOnlyList<ExportRebookReminder> RebookReminders,
    IReadOnlyList<ExportInvite> Invites,
    IReadOnlyList<ExportHelpfulVote> HelpfulVotes,
    IReadOnlyList<ExportPushDevice> PushDevices,
    IReadOnlyList<ExportStaffAccess> StaffAccess,
    IReadOnlyList<ExportInviteMessage>? InviteMessages = null,
    ExportBusiness? Business = null, // only for a business owner
    IReadOnlyList<ExportOfferConsent>? OfferConsents = null,
    IReadOnlyList<ExportBookingMessage>? BookingMessages = null);

// A business owner's own business (the customers' data belongs to the business: Kunder → Eksporter CSV)
public record ExportBusiness(
    string Name,
    string? OrgNumber,
    string Address,
    string PostalCode,
    string City,
    string PhoneNumber,
    string? ContactEmail,
    string? Website,
    string? Description,
    string? ReferralSource,
    DateTime CreatedUtc,
    DateTime? ApprovedUtc,
    DateTime? DataProcessingAcceptedUtc,
    bool WeeklyReport,
    DateTime? ProInterestUtc);

// ReminderEmail / SoonNotice: the choices under Varsler
public record ExportAccount(string FullName, string Email, string? Phone, bool EmailConfirmed, bool ReminderEmail,
    bool SoonNotice);

public record ExportBooking(
    DateTime StartUtc,
    DateTime EndUtc,
    string Status,
    string Business,
    string Service,
    string Employee,
    string CustomerName,
    string CustomerPhone,
    string CustomerEmail,
    string? Note,
    bool MarketingConsent,
    DateTime? MarketingConsentUtc,
    string? VisitAddress = null);

public record ExportReview(DateTime CreatedUtc, string Business, int Stars, string? Comment, string? BusinessReply,
    string? PhotoUrl, string? HiddenReason);

public record ExportNotification(DateTime CreatedUtc, string Text, bool IsRead);

public record ExportFavorite(DateTime CreatedUtc, string Business);

// "Tilbud": businesses the customer said yes to offers from, and where
public record ExportOfferConsent(DateTime CreatedUtc, string Business, string Source);

public record ExportLoyaltyReward(DateTime RedeemedUtc, string Business);

// "Si fra hvis det blir ledig"
public record ExportWaitlistEntry(DateOnly Date, string Business, string Service, DateTime CreatedUtc, bool Notified);

// "Tid for ny time?"
public record ExportRebookReminder(string Business, string Service, int Weeks, DateTime CreatedUtc);

// BESTI sammen: the invitations the customer sent
public record ExportInvite(DateTime CreatedUtc, string Business, string Service, DateTime StartUtc, int Persons,
    string Status, string Phone, string? Note);

// "Nyttig" on other customers' reviews
public record ExportHelpfulVote(DateTime CreatedUtc, string Business);

// "Varsler på telefonen": which push service each device uses (the address itself is a long secret)
public record ExportPushDevice(DateTime CreatedUtc, string PushService);

// "/ansatt": the businesses where the account sees its own work calendar
public record ExportStaffAccess(string Business, string Employee);

// BESTI-chat lines and greetings I wrote in invitations (Kind = Chat or Hilsen)
public record ExportInviteMessage(DateTime CreatedUtc, string Kind, string Business, string Service, string Text);

// "Meldinger" about my visits: From = the business's name or "Deg"
public record ExportBookingMessage(DateTime CreatedUtc, string Business, string From, string Text, string? PhotoUrl);
