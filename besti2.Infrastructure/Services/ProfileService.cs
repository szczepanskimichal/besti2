using besti2.Application.Accounts;
using besti2.Application.Bookings;
using besti2.Application.Common;
using besti2.Application.Images;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Services;

public class ProfileService(
    AppDbContext dbContext,
    UserManager<AppUser> userManager,
    IBookingService bookingService,
    IImageStorage? imageStorage = null)
    : IProfileService
{
    // Shown on reviews of a customer who deleted the account
    public const string FormerCustomer = "Tidligere kunde";
    public const string DeletedCustomer = "Slettet kunde";

    // "Slett konto" for an account without a password
    public const string ConfirmDeleteWord = "SLETT";

    public async Task<ProfileDto?> GetAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is null || user.BusinessId is not null
            ? null
            : new ProfileDto(user.FullName ?? "", user.Email ?? "", user.PhoneNumber,
                await userManager.HasPasswordAsync(user), !user.ReminderEmailOff, !user.SoonNoticeOff,
                user.CreatedUtc);
    }

    public async Task<MyDataExport?> ExportAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        // A business owner has no visits or reviews of their own: the login and the business they run
        if (user.BusinessId is Guid businessId)
        {
            return await ExportOwnerAsync(user, businessId, cancellationToken);
        }

        var bookings = await dbContext.Bookings.AsNoTracking()
            .Where(b => b.CustomerUserId == userId)
            .OrderBy(b => b.StartUtc)
            .Select(b => new ExportBooking(b.StartUtc, b.EndUtc, b.Status.ToString(), b.Service.Business.Name,
                (b.ExtraServices == null ? b.Service.Name : b.Service.Name + " + " + b.ExtraServices), b.Employee.Name + " " + b.Employee.LastName, b.CustomerName, b.CustomerPhone,
                b.CustomerEmail, b.CustomerNote, b.MarketingConsent, b.MarketingConsentUtc, b.VisitAddress))
            .ToListAsync(cancellationToken);
        var reviews = await dbContext.Reviews.AsNoTracking()
            .Where(r => r.CustomerUserId == userId)
            .OrderBy(r => r.CreatedUtc)
            .Select(r => new
            {
                r.CreatedUtc, Business = dbContext.Businesses.Where(x => x.Id == r.BusinessId).Select(x => x.Name).First(),
                r.Stars, r.Comment, r.BusinessReply, r.PhotoFileName, r.HiddenReason
            })
            .ToListAsync(cancellationToken);
        var notifications = await dbContext.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderBy(n => n.CreatedUtc)
            .Select(n => new ExportNotification(n.CreatedUtc, n.Text, n.ReadUtc != null))
            .ToListAsync(cancellationToken);
        var favorites = await dbContext.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderBy(f => f.CreatedUtc)
            .Select(f => new ExportFavorite(f.CreatedUtc, f.Business.Name))
            .ToListAsync(cancellationToken);
        var offers = await dbContext.OfferConsents.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.CreatedUtc)
            .Select(c => new ExportOfferConsent(c.CreatedUtc, c.Business.Name, c.Source))
            .ToListAsync(cancellationToken);
        var rewards = await dbContext.LoyaltyRedemptions.AsNoTracking()
            .Where(r => r.CustomerUserId == userId)
            .OrderBy(r => r.RedeemedUtc)
            .Select(r => new ExportLoyaltyReward(r.RedeemedUtc, r.Business.Name))
            .ToListAsync(cancellationToken);

        var waitlist = await dbContext.WaitlistEntries.AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderBy(w => w.Date)
            .Select(w => new ExportWaitlistEntry(w.Date, w.Service.Business.Name, w.Service.Name, w.CreatedUtc,
                w.NotifiedUtc != null))
            .ToListAsync(cancellationToken);
        var rebookReminders = await dbContext.RebookReminders.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.CreatedUtc)
            .Select(r => new ExportRebookReminder(r.Service.Business.Name, r.Service.Name, r.Weeks, r.CreatedUtc))
            .ToListAsync(cancellationToken);
        var invites = await dbContext.BookingInvites.AsNoTracking()
            .Where(i => i.InviterUserId == userId)
            .OrderBy(i => i.CreatedUtc)
            .Select(i => new
            {
                i.CreatedUtc, Business = i.Business.Name, Service = i.Service.Name, i.StartUtc, i.Persons, i.Status,
                i.InviterPhone, i.InviterNote
            })
            .ToListAsync(cancellationToken);
        var inviteMessages = await dbContext.InviteMessages.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.CreatedUtc)
            .Select(m => new ExportInviteMessage(m.CreatedUtc, m.Kind.ToString(), m.Invite.Business.Name,
                m.Invite.Service.Name, m.Text))
            .ToListAsync(cancellationToken);
        var bookingMessages = await dbContext.BookingMessages.AsNoTracking()
            .Where(m => m.Booking.CustomerUserId == userId)
            .OrderBy(m => m.CreatedUtc)
            .Select(m => new { m.CreatedUtc, Business = m.Booking.Service.Business.Name, m.FromBusiness, m.Text,
                m.PhotoFileName })
            .ToListAsync(cancellationToken);
        var helpfulVotes = await dbContext.ReviewHelpfuls.AsNoTracking()
            .Where(h => h.UserId == userId)
            .OrderBy(h => h.CreatedUtc)
            .Select(h => new ExportHelpfulVote(h.CreatedUtc,
                dbContext.Businesses.Where(x => x.Id == h.Review.BusinessId).Select(x => x.Name).First()))
            .ToListAsync(cancellationToken);
        var pushDevices = await dbContext.WebPushSubscriptions.AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderBy(d => d.CreatedUtc)
            .Select(d => new { d.CreatedUtc, d.Endpoint })
            .ToListAsync(cancellationToken);
        var staffAccess = await dbContext.Employees.AsNoTracking()
            .Where(e => e.StaffUserId == userId && !e.IsDeleted)
            .Select(e => new ExportStaffAccess(e.Business.Name, e.Name + " " + e.LastName))
            .ToListAsync(cancellationToken);

        return new MyDataExport(DateTime.UtcNow,
            new ExportAccount(user.FullName ?? "", user.Email ?? "", user.PhoneNumber, user.EmailConfirmed,
                !user.ReminderEmailOff, !user.SoonNoticeOff),
            bookings,
            reviews.Select(r => new ExportReview(r.CreatedUtc, r.Business, r.Stars, r.Comment, r.BusinessReply,
                r.PhotoFileName is null ? null : imageStorage?.GetUrl(r.PhotoFileName), r.HiddenReason)).ToList(),
            notifications, favorites, rewards, waitlist, rebookReminders,
            invites.Select(i => new ExportInvite(i.CreatedUtc, i.Business, i.Service, i.StartUtc, i.Persons,
                i.Status.ToString(), i.InviterPhone, i.InviterNote)).ToList(),
            helpfulVotes,
            pushDevices.Select(d => new ExportPushDevice(d.CreatedUtc,
                Uri.TryCreate(d.Endpoint, UriKind.Absolute, out var uri) ? uri.Host : "")).ToList(),
            staffAccess,
            inviteMessages,
            OfferConsents: offers,
            BookingMessages: bookingMessages.Select(m => new ExportBookingMessage(m.CreatedUtc, m.Business,
                m.FromBusiness ? m.Business : "Deg", m.Text,
                m.PhotoFileName is null ? null : imageStorage?.GetUrl(m.PhotoFileName))).ToList());
    }

    private async Task<MyDataExport?> ExportOwnerAsync(AppUser user, Guid businessId,
        CancellationToken cancellationToken)
    {
        var business = await dbContext.Businesses.AsNoTracking()
            .Where(b => b.Id == businessId)
            .Select(b => new ExportBusiness(b.Name, b.OrgNumber, b.Address, b.PostalCode, b.City, b.PhoneNumber,
                b.Email, b.Website, b.Description, b.ReferralSource, b.CreatedUtc, b.ApprovedUtc,
                b.DataProcessingAcceptedUtc, !b.WeeklyReportOff, b.ProInterestUtc))
            .FirstOrDefaultAsync(cancellationToken);
        if (business is null)
        {
            return null;
        }

        return new MyDataExport(DateTime.UtcNow,
            new ExportAccount(user.FullName ?? "", user.Email ?? "", user.PhoneNumber, user.EmailConfirmed,
                !user.ReminderEmailOff, !user.SoonNoticeOff),
            [], [], [], [], [], [], [], [], [], [], [],
            Business: business);
    }

    public async Task<string?> UpdateAsync(string userId, UpdateMyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await CustomerAsync(userId);
        if (user is null)
        {
            return "Fant ikke kontoen.";
        }

        var name = request.FullName?.Trim() ?? "";
        if (name.Length is 0 or > 100)
        {
            return "Navn er påkrevd (maks 100 tegn).";
        }

        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        if (phone is not null && !PhoneNumber.IsValid(phone))
        {
            return "Oppgi et gyldig telefonnummer, f.eks. 912 34 567, eller la feltet stå tomt.";
        }

        user.FullName = name;
        user.PhoneNumber = phone;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded ? null : "Kunne ikke lagre. Prøv igjen.";
    }

    public async Task<string?> SetNotificationSettingsAsync(string userId, NotificationSettingsRequest request)
    {
        var user = await CustomerAsync(userId);
        if (user is null)
        {
            return "Fant ikke kontoen.";
        }

        user.ReminderEmailOff = !request.ReminderEmail;
        user.SoonNoticeOff = !request.SoonNotice;
        var result = await userManager.UpdateAsync(user);
        return result.Succeeded ? null : "Kunne ikke lagre. Prøv igjen.";
    }

    // Customers and business owners alike (Min Besti → Profil and Panel → Bedriftsprofil)
    public async Task<string?> ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return "Fant ikke kontoen.";
        }

        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return "Det nye passordet må ha minst 6 tegn.";
        }

        // An account from "Fortsett med Google" has no password yet: it makes its first one
        var result = await userManager.HasPasswordAsync(user)
            ? await userManager.ChangePasswordAsync(user, request.CurrentPassword ?? "", request.NewPassword)
            : await userManager.AddPasswordAsync(user, request.NewPassword);
        if (result.Succeeded)
        {
            return null;
        }

        // Tell exactly what is missing, the same words as on sign-up
        return result.Errors.Any(e => e.Code == "PasswordMismatch")
            ? "Nåværende passord er feil."
            : result.Errors.Any(e => e.Code.StartsWith("Password"))
                ? "Passordet må ha minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn."
                : "Passordet kunne ikke endres. Prøv et annet passord.";
    }

    public async Task<string?> DeleteAsync(string userId, DeleteAccountRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await CustomerAsync(userId);
        if (user is null)
        {
            return "Fant ikke kontoen.";
        }

        // Without a password (Google account) the customer types the word SLETT instead
        var hasPassword = await userManager.HasPasswordAsync(user);
        if (hasPassword && !await userManager.CheckPasswordAsync(user, request.Password ?? ""))
        {
            return "Passordet er feil.";
        }

        if (!hasPassword && request.Password?.Trim().ToUpperInvariant() != ConfirmDeleteWord)
        {
            return $"Skriv {ConfirmDeleteWord} for å bekrefte.";
        }

        // 1. Coming visits are cancelled the normal way: the business gets the e-mail and the bell
        var now = DateTime.UtcNow;
        var coming = await dbContext.Bookings
            .Where(b => b.CustomerUserId == userId && b.Status != BookingStatus.Avlyst && b.StartUtc > now)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);
        foreach (var bookingId in coming)
        {
            // Deleting the account cancels every coming visit, also after the free-cancel deadline
            await bookingService.CancelByCustomerAsync(bookingId, userId, ignoreDeadline: true,
                cancellationToken: cancellationToken);
        }

        // 2.–5. All or nothing: the data is never anonymized while the account stays (or the other way round).
        // The in-memory test database has no transactions
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // 2. All visits stay for the business's history, but without who it was
        var bookings = await dbContext.Bookings.Where(b => b.CustomerUserId == userId).ToListAsync(cancellationToken);
        foreach (var booking in bookings)
        {
            booking.CustomerName = DeletedCustomer;
            booking.CustomerPhone = "-";
            booking.CustomerEmail = BookingAnonymizer.AnonymizedEmail;
            booking.CustomerNote = null;
            booking.VisitAddress = null;
            booking.MarketingConsent = false;
            booking.MarketingConsentUtc = null;
            booking.NewTimeTokenHash = null;
            booking.CustomerUserId = null;
        }

        // 3. Reviews keep their stars and text (the business's rating stays fair), but no longer point to a person
        var reviews = await dbContext.Reviews.Where(r => r.CustomerUserId == userId).ToListAsync(cancellationToken);
        var photoFiles = new List<string>();
        foreach (var review in reviews)
        {
            review.CustomerName = FormerCustomer;
            review.CustomerUserId = BookingAnonymizer.AnonymizedUserId;
            // A photo could show the person: it goes with the account (the file is deleted below)
            if (review.PhotoFileName is not null)
            {
                photoFiles.Add(review.PhotoFileName);
                review.PhotoFileName = null;
            }
        }

        // "Meldinger" with businesses about my visits go completely (both sides), with their photos
        var bookingIds = bookings.Select(b => b.Id).ToList();
        var messages = await dbContext.BookingMessages.Where(m => bookingIds.Contains(m.BookingId))
            .ToListAsync(cancellationToken);
        photoFiles.AddRange(messages.Where(m => m.PhotoFileName is not null).Select(m => m.PhotoFileName!));
        dbContext.BookingMessages.RemoveRange(messages);

        // BESTI-chat: what I wrote and my reactions in the others' invitations go too
        dbContext.InviteMessages.RemoveRange(
            await dbContext.InviteMessages.Where(m => m.UserId == userId).ToListAsync(cancellationToken));
        dbContext.InviteReactions.RemoveRange(
            await dbContext.InviteReactions.Where(r => r.UserId == userId).ToListAsync(cancellationToken));
        // "Blokker" both ways, and reports I sent or that were about me (they hold copies of my messages)
        dbContext.UserBlocks.RemoveRange(await dbContext.UserBlocks
            .Where(b => b.BlockerUserId == userId || b.BlockedUserId == userId).ToListAsync(cancellationToken));
        dbContext.ContentReports.RemoveRange(await dbContext.ContentReports
            .Where(r => r.ReporterUserId == userId || r.AuthorUserId == userId).ToListAsync(cancellationToken));

        // BESTI sammen: own invitations go (the visits booked from them stay, anonymized above)
        dbContext.BookingInvites.RemoveRange(await dbContext.BookingInvites.Where(i => i.InviterUserId == userId)
            .ToListAsync(cancellationToken));

        // 4. The customer's bell
        dbContext.Notifications.RemoveRange(
            await dbContext.Notifications.Where(n => n.UserId == userId).ToListAsync(cancellationToken));
        dbContext.WebPushSubscriptions.RemoveRange(
            await dbContext.WebPushSubscriptions.Where(s => s.UserId == userId).ToListAsync(cancellationToken));
        dbContext.WaitlistEntries.RemoveRange(
            await dbContext.WaitlistEntries.Where(w => w.UserId == userId).ToListAsync(cancellationToken));
        dbContext.RebookReminders.RemoveRange(
            await dbContext.RebookReminders.Where(r => r.UserId == userId).ToListAsync(cancellationToken));
        dbContext.Favorites.RemoveRange(
            await dbContext.Favorites.Where(f => f.UserId == userId).ToListAsync(cancellationToken));
        dbContext.OfferConsents.RemoveRange(
            await dbContext.OfferConsents.Where(c => c.UserId == userId).ToListAsync(cancellationToken));
        dbContext.LoyaltyRedemptions.RemoveRange(
            await dbContext.LoyaltyRedemptions.Where(r => r.CustomerUserId == userId).ToListAsync(cancellationToken));
        // "Tips en venn": both sides of every tip go (the other person keeps the visits, not the extra stamp)
        dbContext.FriendTips.RemoveRange(await dbContext.FriendTips
            .Where(t => t.ReferrerUserId == userId || t.FriendUserId == userId).ToListAsync(cancellationToken));
        dbContext.ReviewHelpfuls.RemoveRange(
            await dbContext.ReviewHelpfuls.Where(h => h.UserId == userId).ToListAsync(cancellationToken));
        // The businesses' own notes about this person ("Kunder")
        dbContext.CustomerNotes.RemoveRange(
            await dbContext.CustomerNotes.Where(n => n.CustomerUserId == userId).ToListAsync(cancellationToken));
        // An employee login ("/ansatt") ends with the account; the employee stays in the business
        foreach (var employee in await dbContext.Employees.Where(e => e.StaffUserId == userId)
                     .ToListAsync(cancellationToken))
        {
            employee.StaffUserId = null;
            employee.StaffEmail = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // 5. The account itself
        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            // Not committed: the bookings and reviews keep the name, so trying again works
            return "Kontoen kunne ikke slettes. Prøv igjen.";
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        foreach (var fileName in photoFiles)
        {
            try
            {
                await (imageStorage?.DeleteAsync(fileName, cancellationToken) ?? Task.CompletedTask);
            }
            catch (Exception)
            {
                // The account is deleted anyway; the database no longer points to the file
            }
        }

        return null;
    }

    // Only customer accounts; a business owner cannot use these (a business has its own data)
    private async Task<AppUser?> CustomerAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is null || user.BusinessId is not null ? null : user;
    }
}