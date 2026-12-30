namespace besti2.Application.Businesses;

public interface IBusinessService
{
    Task<BusinessDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    // The public page by its short address (bestiapp.no/klipp-og-stil-frisor-gjovik); null when not found
    // The current address of a business that had {oldSlug} before, or null
    Task<string?> FindRedirectSlugAsync(string oldSlug, CancellationToken cancellationToken = default);
    // Admin: a new page address; the old one keeps working as a redirect. Returns an error message or null
    Task<string?> ChangeSlugAsync(Guid businessId, string? slug, CancellationToken cancellationToken = default);
    Task<BusinessDetailsDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    // "Forslag til {Firma}": a hidden page BESTI set up, opened with its secret preview link before anyone owns it.
    // null when the link is wrong, or the page is visible, taken over, a demo or closed by BESTI
    Task<BusinessDetailsDto?> GetPreviewAsync(string slug, string token, CancellationToken cancellationToken = default);

    // The owner's panel: also a business that is still waiting for approval
    Task<BusinessDetailsDto?> GetForPanelAsync(Guid id, CancellationToken cancellationToken = default);

    // Businesses without a map position (Geonorge was down, or the address was not found) are looked up
    // again in the background. Returns how many got a position
    Task<int> FillMissingLocationsAsync(CancellationToken cancellationToken = default);

    // Returns null when saved, otherwise an error message for the owner
    Task<string?> AddServiceAsync(Guid businessId, CreateServiceRequest request,
        CancellationToken cancellationToken = default);

    // Returns null when saved, otherwise an error message for the owner
    Task<string?> UpdateServiceAsync(Guid businessId, Guid serviceId, CreateServiceRequest request,
        CancellationToken cancellationToken = default);

    // "Forslag for din bransje": the templates for the business's category, without those it already has
    Task<IReadOnlyList<ServiceTemplateDto>> GetServiceTemplatesAsync(Guid businessId,
        CancellationToken cancellationToken = default);

    // Several services at once (the chosen suggestions): all are saved, or none when one is not valid.
    // Returns null when saved, otherwise an error message for the owner
    Task<string?> AddServicesAsync(Guid businessId, IReadOnlyList<CreateServiceRequest> requests,
        CancellationToken cancellationToken = default);

    // Soft delete: returns false when the service was not found
    Task<bool> DeleteServiceAsync(Guid businessId, Guid serviceId,
        CancellationToken cancellationToken = default);

    Task<string?> AddEmployeeAsync(Guid businessId, EmployeeRequest request,
        CancellationToken cancellationToken = default);

    Task<string?> UpdateEmployeeAsync(Guid businessId, Guid employeeId, EmployeeRequest request,
        CancellationToken cancellationToken = default);

    // Soft delete; returns an error when not found or when it is the last employee
    Task<string?> DeleteEmployeeAsync(Guid businessId, Guid employeeId,
        CancellationToken cancellationToken = default);

    // "Velg bakgrunn for siden": one of Business.PageThemes, or null/""/"Classic" for BESTI Classic.
    // false = unknown background or no such business. Used by the owner and by the BESTI admin
    Task<bool> SetPageThemeAsync(Guid businessId, string? theme, CancellationToken cancellationToken = default);

    // Owner edits description and contact info; returns null when saved, otherwise an error message
    Task<string?> UpdateProfileAsync(Guid businessId, UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    // Replaces the weekly opening hours; days missing from the list are closed
    Task<string?> UpdateOpeningHoursAsync(Guid businessId, UpdateOpeningHoursRequest request,
        CancellationToken cancellationToken = default);
}