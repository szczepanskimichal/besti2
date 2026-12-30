using System.Diagnostics;
using System.Security.Claims;
using besti2.Application.Accounts;
using besti2.Application.Admin;
using besti2.Application.Businesses;
using besti2.Application.Feedbacks;
using besti2.Application.Proposals;
using besti2.Application.Images;
using besti2.Application.Reports;
using besti2.Infrastructure.Services;

namespace besti2.Endpoints.Admin;

// /admin on the web: the BESTI team approves businesses, follows them up, reads new reviews, helps customers
// and sees how the system is doing. Every change is written to the log with the admin's e-mail
public static class AdminEndpoints
{
    private static readonly DateTime StartedUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime();

    public static void MapAdminEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin").RequireAuthorization(AdminEmails.Policy);

        // "Gi oss tilbakemelding" from the businesses: open ones first
        group.MapGet("/tilbakemeldinger", async (IFeedbackService feedback, CancellationToken cancellationToken) =>
            Results.Ok(await feedback.GetForAdminAsync(cancellationToken)));

        group.MapGet("/tilbakemeldinger/{id:guid}/bilde", async (Guid id, IFeedbackService feedback,
            CancellationToken cancellationToken) =>
        {
            var image = await feedback.GetScreenshotAsync(id, cancellationToken);
            return image is null ? Results.NotFound() : Results.File(image, "image/webp");
        });

        group.MapPost("/tilbakemeldinger/{id:guid}/behandlet", async (Guid id, bool? angre, IFeedbackService feedback,
                CancellationToken cancellationToken) =>
            await feedback.SetHandledAsync(id, angre != true, DateTime.UtcNow, cancellationToken)
                ? Results.NoContent()
                : Results.NotFound());

        // "Få et forslag gratis": businesses that want BESTI to make their page, open ones first
        group.MapGet("/forslag", async (IProposalService proposals, CancellationToken cancellationToken) =>
            Results.Ok(await proposals.GetForAdminAsync(cancellationToken)));

        group.MapPost("/forslag/{id:guid}/behandlet", async (Guid id, bool? angre, IProposalService proposals,
                CancellationToken cancellationToken) =>
            await proposals.SetHandledAsync(id, angre != true, DateTime.UtcNow, cancellationToken)
                ? Results.NoContent()
                : Results.NotFound());

        // "Rapporter" from customers and businesses: open ones first
        group.MapGet("/rapporter", async (IReportService reports, CancellationToken cancellationToken) =>
            Results.Ok(await reports.GetForAdminAsync(cancellationToken)));

        group.MapPost("/rapporter/{id:guid}/behandlet", async (Guid id, bool? angre, IReportService reports,
                CancellationToken cancellationToken) =>
            await reports.SetHandledAsync(id, angre != true, DateTime.UtcNow, cancellationToken)
                ? Results.NoContent()
                : Results.NotFound());

        // Hide the review or delete the message
        group.MapPost("/rapporter/{id:guid}/fjern", async (Guid id, IReportService reports,
                CancellationToken cancellationToken) =>
            await reports.RemoveContentAsync(id, DateTime.UtcNow, cancellationToken)
                ? Results.NoContent()
                : Results.NotFound());

        group.MapGet("/overview", async (IAdminService adminService, CancellationToken cancellationToken) =>
            Results.Ok(await adminService.GetOverviewAsync(DateTime.UtcNow, cancellationToken)));

        group.MapGet("/businesses", async (string? status, string? q, IAdminService adminService,
                CancellationToken cancellationToken) =>
            Results.Ok(await adminService.GetBusinessesAsync(status, q, DateTime.UtcNow, cancellationToken)));

        group.MapGet("/businesses/{id:guid}", async (Guid id, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var business = await adminService.GetBusinessAsync(id, DateTime.UtcNow, cancellationToken);
            return business is null ? Results.NotFound() : Results.Ok(business);
        });

        group.MapPut("/businesses/{id:guid}/note", async (Guid id, AdminNoteRequest request, ClaimsPrincipal principal,
            IAdminService adminService, CancellationToken cancellationToken) =>
        {
            var error = await adminService.SetNoteAsync(id, request.Note, cancellationToken);
            if (error is null)
            {
                await adminService.LogAsync(AdminEmail(principal), "Endret notatet", id, cancellationToken);
            }

            return error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
        });

        // "Vi setter opp alt for deg": a hidden page from the salon's price list, taken over by the owner later
        group.MapPost("/businesses", async (AdminSetupRequest request, ClaimsPrincipal principal,
            IBusinessSetupService setupService, IAdminService adminService, CancellationToken cancellationToken) =>
        {
            var result = await setupService.CreateAsync(request, cancellationToken);
            if (result.BusinessId is not Guid id)
            {
                return Results.BadRequest(new { message = result.Error });
            }

            await adminService.LogAsync(AdminEmail(principal), $"Satte opp {request.BusinessName.Trim()}", id,
                cancellationToken);
            return Results.Ok(new { id });
        });

        group.MapPost("/businesses/{id:guid}/owner-invite", async (Guid id, AdminOwnerInviteRequest request,
            ClaimsPrincipal principal, IBusinessSetupService setupService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var error = await setupService.InviteOwnerAsync(id, request.Email, DateTime.UtcNow, cancellationToken);
            if (error is null)
            {
                await adminService.LogAsync(AdminEmail(principal),
                    $"Sendte lenken for å ta over siden til {request.Email?.Trim().ToLowerInvariant()}", id,
                    cancellationToken);
            }

            return ToResult(error);
        });

        // "Forslag til {Firma}": the preview link for a hidden page nobody owns yet (made once, then the same link)
        group.MapPost("/businesses/{id:guid}/preview-link", async (Guid id, IBusinessSetupService setupService,
            CancellationToken cancellationToken) =>
        {
            var token = await setupService.PreviewTokenAsync(id, cancellationToken);
            return token is null
                ? Results.BadRequest(new { message = "Forhåndsvisning går bare for en skjult side uten eier." })
                : Results.Ok(new { token });
        });

        // Logo, photos and description for a page nobody owns yet (e.g. from the salon's Instagram), so the
        // preview looks like their own page. After the take-over the owner changes them in the panel
        group.MapGet("/businesses/{id:guid}/media", async (Guid id, IBusinessSetupService setupService,
            IBusinessService businessService, CancellationToken cancellationToken) =>
        {
            if (!await setupService.IsUnclaimedAsync(id, cancellationToken)
                || await businessService.GetForPanelAsync(id, cancellationToken) is not { } business)
            {
                return Results.NotFound();
            }

            return Results.Ok(new AdminBusinessMediaDto(business.LogoUrl, business.Description, business.Gallery));
        });

        group.MapPost("/businesses/{id:guid}/logo", async (Guid id, IFormFile file, ClaimsPrincipal principal,
            IBusinessSetupService setupService, IBusinessImageService imageService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            if (!await setupService.IsUnclaimedAsync(id, cancellationToken))
            {
                return Results.BadRequest(new { message = BusinessSetupService.NotUnclaimed });
            }

            await using var stream = file.OpenReadStream();
            var error = await imageService.SetLogoAsync(id, stream, file.Length, cancellationToken);
            if (error is null)
            {
                await adminService.LogAsync(AdminEmail(principal), "Lastet opp logo (side uten eier)", id,
                    cancellationToken);
            }

            return ToResult(error);
        }).DisableAntiforgery().RequireRateLimiting("upload");

        group.MapPost("/businesses/{id:guid}/gallery", async (Guid id, IFormFile file, ClaimsPrincipal principal,
            IBusinessSetupService setupService, IBusinessImageService imageService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            if (!await setupService.IsUnclaimedAsync(id, cancellationToken))
            {
                return Results.BadRequest(new { message = BusinessSetupService.NotUnclaimed });
            }

            await using var stream = file.OpenReadStream();
            var error = await imageService.AddGalleryImageAsync(id, stream, file.Length, cancellationToken);
            if (error is null)
            {
                await adminService.LogAsync(AdminEmail(principal), "Lastet opp bilde (side uten eier)", id,
                    cancellationToken);
            }

            return ToResult(error);
        }).DisableAntiforgery().RequireRateLimiting("upload");

        group.MapDelete("/businesses/{id:guid}/gallery/{imageId:guid}", async (Guid id, Guid imageId,
            ClaimsPrincipal principal, IBusinessSetupService setupService, IBusinessImageService imageService,
            IAdminService adminService, CancellationToken cancellationToken) =>
        {
            if (!await setupService.IsUnclaimedAsync(id, cancellationToken))
            {
                return Results.BadRequest(new { message = BusinessSetupService.NotUnclaimed });
            }

            if (!await imageService.DeleteGalleryImageAsync(id, imageId, cancellationToken))
            {
                return Results.NotFound();
            }

            await adminService.LogAsync(AdminEmail(principal), "Slettet bilde (side uten eier)", id, cancellationToken);
            return Results.NoContent();
        });

        // "Adresse til siden": a shorter address on request; the old address redirects for good
        group.MapPut("/businesses/{id:guid}/slug", async (Guid id, SlugRequest request, ClaimsPrincipal principal,
            IBusinessService businessService, IAdminService adminService, CancellationToken cancellationToken) =>
        {
            var error = await businessService.ChangeSlugAsync(id, request.Slug, cancellationToken);
            if (error is not null)
            {
                return Results.BadRequest(new { message = error });
            }

            await adminService.LogAsync(AdminEmail(principal), $"Endret adressen til {request.Slug?.Trim().ToLowerInvariant()}", id,
                cancellationToken);
            return Results.NoContent();
        });

        // "Velg bakgrunn for siden" on request from the firm: also for pages the firm already owns
        group.MapPut("/businesses/{id:guid}/theme", async (Guid id, PageThemeRequest request, ClaimsPrincipal principal,
            IBusinessService businessService, IAdminService adminService, CancellationToken cancellationToken) =>
        {
            if (!await businessService.SetPageThemeAsync(id, request.Theme, cancellationToken))
            {
                return Results.BadRequest(new { message = "Velg en av bakgrunnene." });
            }

            await adminService.LogAsync(AdminEmail(principal), $"Endret bakgrunn til {request.Theme ?? "Classic"}", id,
                cancellationToken);
            return Results.NoContent();
        });

        group.MapPut("/businesses/{id:guid}/description", async (Guid id, AdminDescriptionRequest request,
            ClaimsPrincipal principal, IBusinessSetupService setupService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var error = await setupService.SetDescriptionAsync(id, request.Description, cancellationToken);
            if (error is null)
            {
                await adminService.LogAsync(AdminEmail(principal), "Endret beskrivelsen (side uten eier)", id,
                    cancellationToken);
            }

            return ToResult(error);
        });

        // Only a page nobody has taken over yet (a typo, or the salon said no)
        group.MapPost("/businesses/{id:guid}/delete-unclaimed", async (Guid id, ClaimsPrincipal principal,
            IBusinessRegistrationService registrationService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            var name = (await adminService.GetBusinessAsync(id, DateTime.UtcNow, cancellationToken))?.Business.Name;
            if (!await registrationService.DeleteUnclaimedByIdAsync(id, cancellationToken))
            {
                return Results.BadRequest(new { message = "Bare en side uten eier kan slettes her." });
            }

            await adminService.LogAsync(AdminEmail(principal), $"Slettet {name} (uten eier)", id, cancellationToken);
            return Results.NoContent();
        });

        // Same as the one-click link in the e-mail: the owner gets the "godkjent" mail
        group.MapPost("/businesses/{id:guid}/approve", async (Guid id, ClaimsPrincipal principal,
            IBusinessRegistrationService registrationService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            if (!await registrationService.ApproveByIdAsync(id, cancellationToken))
            {
                return Results.NotFound();
            }

            var name = (await adminService.GetBusinessAsync(id, DateTime.UtcNow, cancellationToken))?.Business.Name;
            await adminService.LogAsync(AdminEmail(principal), $"Godkjente {name}", id, cancellationToken);
            return Results.NoContent();
        });

        // Deletes the registration and the owner account (only while it waits for approval)
        group.MapPost("/businesses/{id:guid}/reject", async (Guid id, ClaimsPrincipal principal,
            IBusinessRegistrationService registrationService, IAdminService adminService,
            CancellationToken cancellationToken) =>
        {
            // The name first: the business is gone afterwards
            var name = (await adminService.GetBusinessAsync(id, DateTime.UtcNow, cancellationToken))?.Business.Name;
            if (!await registrationService.RejectByIdAsync(id, cancellationToken))
            {
                return Results.NotFound();
            }

            await adminService.LogAsync(AdminEmail(principal), $"Avviste og slettet registreringen {name}", id,
                cancellationToken);
            return Results.NoContent();
        });

        // "Steng bedriften" / "Åpne igjen": hidden from customers, the owner is told why
        group.MapPost("/businesses/{id:guid}/suspend", async (Guid id, AdminReasonRequest request,
            ClaimsPrincipal principal, IAdminService adminService, CancellationToken cancellationToken) =>
            ToResult(await adminService.SuspendBusinessAsync(id, request.Reason, AdminEmail(principal),
                cancellationToken)));

        group.MapPost("/businesses/{id:guid}/reopen", async (Guid id, ClaimsPrincipal principal,
                IAdminService adminService, CancellationToken cancellationToken) =>
            ToResult(await adminService.ReopenBusinessAsync(id, AdminEmail(principal), cancellationToken)));

        // skjult=true: only the hidden ones
        group.MapGet("/reviews", async (bool? skjult, IAdminService adminService,
                CancellationToken cancellationToken) =>
            Results.Ok(await adminService.GetLatestReviewsAsync(skjult == true ? 200 : 50, skjult == true,
                cancellationToken)));

        group.MapPost("/reviews/{id:guid}/hide", async (Guid id, AdminReasonRequest request,
            ClaimsPrincipal principal, IAdminService adminService, CancellationToken cancellationToken) =>
            ToResult(await adminService.HideReviewAsync(id, request.Reason, AdminEmail(principal),
                cancellationToken)));

        group.MapPost("/reviews/{id:guid}/show", async (Guid id, ClaimsPrincipal principal,
                IAdminService adminService, CancellationToken cancellationToken) =>
            ToResult(await adminService.ShowReviewAsync(id, AdminEmail(principal), cancellationToken)));

        // The fixed reasons for the two forms above
        group.MapGet("/reasons", () => Results.Ok(new
        {
            review = AdminService.ReviewReasons,
            suspend = AdminService.SuspendReasons
        }));

        // Support: one customer by the exact e-mail or phone number
        group.MapGet("/customers", async (string? q, IAdminService adminService,
                CancellationToken cancellationToken) =>
            Results.Ok(await adminService.FindCustomersAsync(q ?? "", DateTime.UtcNow, cancellationToken)));

        group.MapPost("/customers/{id}/resend-confirmation", async (string id, ClaimsPrincipal principal,
            ICustomerAccountService accountService, IAdminService adminService, CancellationToken cancellationToken) =>
        {
            var error = await accountService.ResendConfirmationAsync(id, cancellationToken);
            if (error is null)
            {
                await adminService.LogAsync(AdminEmail(principal), "Sendte ny bekreftelseslenke til en kunde", null,
                    cancellationToken);
            }

            return ToResult(error);
        });

        // "Systemstatus": version, database, backup, e-mails waiting, background jobs
        group.MapGet("/health", async (IConfiguration configuration, IAdminService adminService,
                CancellationToken cancellationToken) =>
            Results.Ok(await adminService.GetHealthAsync(configuration["BESTI_VERSION"], StartedUtc, DateTime.UtcNow,
                cancellationToken)));

        group.MapGet("/log", async (IAdminService adminService, CancellationToken cancellationToken) =>
            Results.Ok(await adminService.GetLogAsync(200, cancellationToken)));
    }

    // The e-mail is the user name, so it is in the login itself
    private static string AdminEmail(ClaimsPrincipal principal) => principal.Identity?.Name ?? "ukjent";

    private static IResult ToResult(string? error) =>
        error is null ? Results.NoContent() : Results.BadRequest(new { message = error });
}
