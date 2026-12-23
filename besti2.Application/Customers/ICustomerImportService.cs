namespace besti2.Application.Customers;

public interface ICustomerImportService
{
    // (result, null) or (null, the error for the whole file)
    Task<(CustomerImportResultDto? Result, string? Error)> ImportAsync(Guid businessId, CustomerImportRequest request,
        CancellationToken cancellationToken = default);

    // "Legg til kunde": one customer typed in by hand, without a visit. Returns the customer key for the card,
    // or an error (also when a customer with the same phone is already here)
    Task<(string? Key, string? Error)> AddOneAsync(Guid businessId, AddCustomerRequest request,
        CancellationToken cancellationToken = default);

    // "Fjern fra Kunder": an imported customer who has never booked here, with the note; false = not found
    Task<bool> RemoveAsync(Guid businessId, string key, CancellationToken cancellationToken = default);
}
