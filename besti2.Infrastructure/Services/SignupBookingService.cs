using System.Text.Json;
using System.Text.RegularExpressions;
using besti2.Application.Accounts;
using besti2.Application.Bookings;
using besti2.Application.Common;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Services.Bookings;
using Microsoft.AspNetCore.Identity;

namespace besti2.Infrastructure.Services;

// Account and booking in one step: the time waits on the new account until the e-mail is confirmed.
// The booking itself is made by the normal BookingService, so every rule (free slot, opening hours,
// no double booking, mails to the business) is the same as for a logged-in customer
public partial class SignupBookingService(
    UserManager<AppUser> userManager,
    ICustomerAccountService accountService,
    IBookingService bookingService,
    Func<DateTime>? now = null)
    : ISignupBookingService
{
    // A remembered time older than this is not booked any more (the customer has long moved on)
    private static readonly TimeSpan MaxWait = TimeSpan.FromHours(48);

    private DateTime Now => now?.Invoke() ?? DateTime.UtcNow;

    public async Task<string?> RegisterAndHoldAsync(RegisterAndBookRequest request,
        CancellationToken cancellationToken = default)
    {
        // Checked before the account is made, so a wrong phone never leaves a half sign-up behind
        if (!PhoneNumber.IsValid(request.Phone))
        {
            return "Oppgi et gyldig telefonnummer, f.eks. 912 34 567.";
        }

        if (!SlugPattern().IsMatch(request.BusinessSlug ?? ""))
        {
            return "Noe gikk galt. Last inn siden på nytt.";
        }

        if (request.Note is { Length: > 500 })
        {
            return "Kommentaren kan ha maks 500 tegn.";
        }

        // A returning customer who types the e-mail again: point to "Logg inn" (it comes back to this time),
        // not the general "in use" text that talks about business accounts
        var existing = await userManager.FindByEmailAsync((request.Email ?? "").Trim().ToLowerInvariant());
        if (existing is { EmailConfirmed: true, BusinessId: null })
        {
            return ExistingAccountMessage;
        }

        var error = await accountService.RegisterAsync(
            new RegisterCustomerRequest(request.FullName, request.Email, request.Password), cancellationToken,
            forBooking: true);
        if (error is not null)
        {
            return error;
        }

        var user = await userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant());
        if (user is null || user.EmailConfirmed || user.BusinessId is not null)
        {
            return null;
        }

        var pending = new PendingBooking(request.BusinessSlug!, new CreateBookingRequest(
            request.ServiceId, request.EmployeeId, request.StartUtc, "", request.Phone.Trim(), "",
            request.MarketingConsent, request.Note, Math.Max(1, request.Units), request.Source, request.TipsCode,
            request.VisitAddress, ExtraServiceIds: request.ExtraServiceIds?.Take(AvailabilityService.MaxExtraServices + 1)
                .ToList()));
        user.PendingBookingJson = JsonSerializer.Serialize(pending);
        user.PendingBookingUtc = Now;
        // The phone also fills in the next booking form
        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            user.PhoneNumber = request.Phone.Trim();
        }

        await userManager.UpdateAsync(user);
        return null;
    }

    public async Task<SignupBookingResult?> CompleteAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user?.PendingBookingJson is null)
        {
            return null;
        }

        var pending = JsonSerializer.Deserialize<PendingBooking>(user.PendingBookingJson);
        var savedUtc = user.PendingBookingUtc;
        // Emptied first: a second click on the same link never books twice
        user.PendingBookingJson = null;
        user.PendingBookingUtc = null;
        await userManager.UpdateAsync(user);
        if (pending is null)
        {
            return null;
        }

        var request = pending.Request;
        if (savedUtc is null || Now - savedUtc > MaxWait)
        {
            return Result(pending, "Expired", "Det er for lenge siden du valgte tiden. Velg en ny tid.");
        }

        // Name and e-mail come from the account, like every other booking
        var result = await bookingService.CreateAsync(
            request with { CustomerName = user.FullName ?? "", CustomerEmail = user.Email ?? "" }, user.Id,
            cancellationToken);
        return result.Outcome switch
        {
            CreateBookingOutcome.Created => Result(pending, "Created"),
            CreateBookingOutcome.SlotTaken => Result(pending, "SlotTaken",
                "Noen rakk å bestille tiden før deg. Velg en annen tid."),
            CreateBookingOutcome.CustomerBusy => Result(pending, "CustomerBusy",
                "Du har allerede en time på dette tidspunktet."),
            CreateBookingOutcome.Invalid => Result(pending, "Invalid", result.Error),
            _ => Result(pending, "NotFound", "Tjenesten finnes ikke lenger.")
        };
    }

    // The extra services go back too, so "Velg en ny tid" keeps the same visit (e.g. lashes + brows)
    private static SignupBookingResult Result(PendingBooking pending, string outcome, string? message = null) =>
        new(outcome, pending.BusinessSlug, pending.Request.ServiceId, pending.Request.EmployeeId,
            pending.Request.StartUtc, message, pending.Request.ExtraServiceIds);

    public const string ExistingAccountMessage =
        "Du har allerede en BESTI-konto med denne e-posten. Trykk «Har du konto? Logg inn» under skjemaet, så kommer du tilbake til tiden du valgte.";

    private record PendingBooking(string BusinessSlug, CreateBookingRequest Request);

    [GeneratedRegex("^[a-z0-9-]{1,80}$")]
    private static partial Regex SlugPattern();
}
