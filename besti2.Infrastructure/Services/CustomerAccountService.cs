using besti2.Application.Accounts;
using besti2.Application.Email;
using besti2.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace besti2.Infrastructure.Services;

// webBaseUrl = address of the Next.js site, used in the confirmation link
public class CustomerAccountService(
    UserManager<AppUser> userManager,
    IEmailService emailService,
    string webBaseUrl,
    MailLimiter? mailLimiter = null)
    : ICustomerAccountService
{
    private readonly MailLimiter limiter = mailLimiter ?? new MailLimiter();

    public async Task<string?> RegisterAsync(RegisterCustomerRequest request,
        CancellationToken cancellationToken = default, bool forBooking = false)
    {
        if (string.IsNullOrWhiteSpace(request.FullName)
            || string.IsNullOrWhiteSpace(request.Email)
            || !request.Email.Contains('@')
            || string.IsNullOrWhiteSpace(request.Password)
            || request.FullName.Length > 100
            || request.Email.Length > 250)
        {
            return "Fyll ut alle feltene.";
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var existing = await userManager.FindByEmailAsync(email);

        // Signed up before but never confirmed (e.g. the mail got lost): send a new link instead of an error
        if (existing is { EmailConfirmed: false, BusinessId: null })
        {
            // The newest sign-up decides the name and password. Otherwise a stranger could sign up with
            // someone else's e-mail and his own password, and the real owner would activate HIS password
            // by clicking the link. Changing the password also makes older links stop working.
            var passwordError = await CheckPasswordAsync(request.Password);
            if (passwordError is not null)
            {
                return passwordError;
            }

            // Checked before the password change below, because that change makes the link already sent stop working
            if (!limiter.TryReserve(email))
            {
                return MailLimiter.TryLaterMessage;
            }

            existing.FullName = request.FullName.Trim();
            var removed = await userManager.RemovePasswordAsync(existing);
            var added = removed.Succeeded ? await userManager.AddPasswordAsync(existing, request.Password) : removed;
            if (!added.Succeeded)
            {
                return "Kunne ikke opprette kontoen. Prøv igjen.";
            }

            await TrySendConfirmationAsync(existing, cancellationToken, forBooking);
            return null;
        }

        if (existing is not null)
        {
            return
                "E-postadressen er allerede i bruk. Har du en bedriftskonto? Bruk en annen e-post for kundekonto, eller logg inn.";
        }

        // Customer = account without BusinessId; must confirm the email before logging in
        var user = new AppUser
        {
            UserName = email, Email = email, FullName = request.FullName.Trim(), CreatedUtc = DateTime.UtcNow
        };
        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            return "Passordet må ha minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.";
        }

        if (!limiter.TryReserve(email))
        {
            // Only when today's limit is used up: the account is kept, signing up again later sends the link
            return MailLimiter.TryLaterMessage;
        }

        // The account is kept even if the mail fails; signing up again sends a new link
        await TrySendConfirmationAsync(user, cancellationToken, forBooking);
        return null;
    }

    public async Task<bool> ConfirmEmailAsync(ConfirmEmailRequest request)
    {
        // A cut-off link without id or code is simply "invalid", not a server error
        if (string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Code))
        {
            return false;
        }

        var user = await userManager.FindByIdAsync(request.UserId);
        if (user is null)
        {
            return false;
        }

        var result = await userManager.ConfirmEmailAsync(user, request.Code);
        return result.Succeeded;
    }

    // null when the password follows the rules, otherwise the message for the form
    public async Task<string?> ResendConfirmationAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || user.BusinessId is not null)
        {
            return "Fant ikke kundekontoen.";
        }

        if (user.EmailConfirmed)
        {
            return "E-posten er allerede bekreftet.";
        }

        if (!limiter.TryReserve(user.Email!))
        {
            return MailLimiter.TryLaterMessage;
        }

        return await TrySendConfirmationAsync(user, cancellationToken) ? null : "E-posten kunne ikke sendes. Prøv igjen.";
    }

    private async Task<string?> CheckPasswordAsync(string password)
    {
        foreach (var validator in userManager.PasswordValidators)
        {
            if (!(await validator.ValidateAsync(userManager, new AppUser(), password)).Succeeded)
            {
                return "Passordet må ha minst 6 tegn, stor og liten bokstav, et tall og et spesialtegn.";
            }
        }

        return null;
    }

    // Builds the confirmation link and mails it; a mail error must not break sign-up
    private async Task<bool> TrySendConfirmationAsync(AppUser user, CancellationToken cancellationToken,
        bool forBooking = false)
    {
        var code = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = $"{webBaseUrl}/bekreft-epost?id={Uri.EscapeDataString(user.Id)}&kode={Uri.EscapeDataString(code)}";
        var body = forBooking
            // Signed up under a chosen time: the click books it (no business name from the form either)
            ? "Hei!\n\n" +
              "Du er nesten ferdig. Klikk på lenken for å bekrefte e-postadressen din, så blir timen du valgte bestilt:\n" +
              $"{link}\n\n" +
              "Har du ikke bestilt noe hos BESTI, kan du se bort fra denne e-posten."
            // No name from the form in the mail: it goes to an address nobody has confirmed yet
            : "Hei!\n\n" +
              "Takk for at du opprettet en konto hos BESTI.\n" +
              $"Klikk på lenken for å bekrefte e-postadressen din:\n{link}\n\n" +
              "Har du ikke opprettet en konto, kan du se bort fra denne e-posten.";
        var subject = forBooking ? "Bekreft e-posten for å fullføre bestillingen" : "Bekreft e-postadressen din hos BESTI";
        try
        {
            await emailService.SendAsync(user.Email!, subject, body, cancellationToken);
            return true;
        }
        catch (Exception)
        {
            // Mail server down or slow: the account is kept, the customer can sign up again for a new link
            return false;
        }
    }
}