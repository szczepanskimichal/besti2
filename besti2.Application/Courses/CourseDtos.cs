namespace besti2.Application.Courses;

// A coming course date on the booking page: when, who holds it and how many places are left
public record CourseDateDto(
    Guid Id,
    DateTime StartUtc,
    DateTime EndUtc,
    int Days,
    Guid EmployeeId,
    string EmployeeName,
    int Capacity,
    int PlacesLeft);

// The same date in the panel, with everyone who has a place (cancelled ones are left out)
public record PanelCourseDateDto(
    Guid Id,
    DateTime StartUtc,
    DateTime EndUtc,
    int Days,
    Guid EmployeeId,
    string EmployeeName,
    int Capacity,
    IReadOnlyList<CourseParticipantDto> Participants);

public record CourseParticipantDto(
    Guid BookingId,
    string Name,
    string Phone,
    string Email,
    string Status,
    string? Note);

// "Legg til kursdato": the first day, the hours (the same every day) and how many days in a row
public record CreateCourseDateRequest(
    Guid EmployeeId,
    DateOnly Date,
    TimeOnly FromTime,
    TimeOnly ToTime,
    int Days = 1);

public record CreateCourseDateResult(PanelCourseDateDto? CourseDate, string? Error = null);

public enum DeleteCourseDateOutcome
{
    Deleted,
    NotFound,
    HasParticipants
}

public interface ICourseService
{
    // Coming dates of a kurs for the booking page (null = no such kurs)
    Task<IReadOnlyList<CourseDateDto>?> GetComingAsync(Guid serviceId, CancellationToken cancellationToken = default);

    // All dates of a kurs of this business from yesterday on, with the participants (null = not this business's)
    Task<IReadOnlyList<PanelCourseDateDto>?> GetForPanelAsync(Guid businessId, Guid serviceId,
        CancellationToken cancellationToken = default);

    // null = the service or the employee is not this business's
    Task<CreateCourseDateResult?> CreateAsync(Guid businessId, Guid serviceId, CreateCourseDateRequest request,
        CancellationToken cancellationToken = default);

    Task<DeleteCourseDateOutcome> DeleteAsync(Guid businessId, Guid courseDateId,
        CancellationToken cancellationToken = default);
}
