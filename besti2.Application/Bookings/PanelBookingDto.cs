namespace besti2.Application.Bookings;

public record PanelBookingDto(
    Guid Id,
    DateTime StartUtc,
    DateTime EndUtc,
    string Status,
    string ServiceName,
    string EmployeeName,
    string CustomerName,
    string CustomerPhone,
    string CustomerEmail,
    string? CustomerNote,
    Guid EmployeeId, // the calendar puts the booking in this employee's column
    DateTime? PreviousStartUtc = null, // set while a moved visit waits for the customer
    int NoShowCount = 0, // "Møtte ikke" for this customer at this business
    Guid? InviteId = null, // BESTI sammen: all visits of one group share it (👯 in the calendar)
    PanelGroupDto? Group = null,
    string? CustomerKey = null, // "Kunder": the customer's card (null = anonymized)
    string? SalonNote = null, // the business's own note about this customer
    bool CanMessage = false, // booked with a customer account: "Meldinger" works
    string? Attendance = null, // "Bekreft at du kommer": Kommer, Spurt (no answer yet) or null (not asked)
    int WaitlistCount = 0, // an unanswered visit: customers on the venteliste that day for this business
    int? SeriesWeeks = null, // "Fast time": every N weeks (null = a single visit)
    string? VisitAddress = null, // "Vi kommer til deg": where the job is done
    Guid? CourseDateId = null, // kurs: the course date of this place (the calendar shows one block per date)
    int CourseCapacity = 1, // kurs: places on the date
    int CourseDays = 1, // kurs: days in a row with the same hours
    Guid? ServiceId = null
);

// BESTI sammen seen by the business: how many places, how many said yes, until when the others can answer.
// Open = more people may still join; when it closes, the count is final
public record PanelGroupDto(
    Guid Id,
    int Persons,
    int Joined,
    DateTime ExpiresUtc,
    bool Open,
    string OrganizerName,
    bool OrganizerComes,
    bool OrganizerPays, // "Jeg spanderer": the organizer pays for the whole group
    bool IsOrganizer, // this booking is the organizer's own visit
    IReadOnlyList<string> Names // everyone booked, in the order they said yes
);