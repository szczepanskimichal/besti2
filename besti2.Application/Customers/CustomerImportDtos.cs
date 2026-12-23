namespace besti2.Application.Customers;

// "Importer kunder": the rows of a CSV file from another system, after the business chose which column is what.
// Line = the line in the file, so a problem can say where it is. Date, Time, Service and Employee = a coming
// visit on the same row ("Flytt til BESTI på én kveld"); empty when the file is only a customer list
public record CustomerImportRow(int Line, string? Name, string? Phone, string? Email, string? Note,
    string? Date = null, string? Time = null, string? Service = null, string? Employee = null);

// Save = false only checks the rows and counts (the preview before "Importer").
// ServiceMap / EmployeeMap: a name from the file (lower case) the business has matched to one of its own
// services / employees. EmployeeMap[""] = the employee for visits without one
public record CustomerImportRequest(IReadOnlyList<CustomerImportRow>? Rows, bool Save, bool Confirmed,
    IReadOnlyDictionary<string, Guid>? ServiceMap = null, IReadOnlyDictionary<string, Guid>? EmployeeMap = null);

public record CustomerImportProblem(int Line, string Message);

// Added = new in Kunder; Existing = already a customer here (from a booking or an earlier import);
// Duplicates = the same phone again in the file; Skipped = rows without a name or a valid phone;
// Problems = the first ones with their line, also rows imported without a bad e-mail.
// Visits: Appointments = coming visits added (or to add); AppointmentsTaken = the employee already has a visit
// then (also the same file imported twice); PastAppointments = visits already over, left out;
// UnknownServices / UnknownEmployees = names in the file the business must match first
public record CustomerImportResultDto(
    bool Saved,
    int Added,
    int Existing,
    int Duplicates,
    int Skipped,
    int NotesAdded,
    IReadOnlyList<CustomerImportProblem> Problems,
    int Appointments = 0,
    int AppointmentsTaken = 0,
    int PastAppointments = 0,
    IReadOnlyList<string>? UnknownServices = null,
    IReadOnlyList<string>? UnknownEmployees = null);

// "Legg til kunde" in Kunder: name and phone are needed, e-mail and the business's note are optional
public record AddCustomerRequest(string? Name, string? Phone, string? Email, string? Note);
