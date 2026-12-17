namespace besti2.Domain.Entities;

// One date of a kurs or group class (Service.MaxParticipants > 1): customers book a place until it is full.
// It may last several days in a row with the same hours (a weekend course: Saturday and Sunday 10-15)
public class CourseDate
{
    public Guid Id { get; set; }

    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    // Who holds the course: busy for every other booking from start to end
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    // Start of the first day and end of the last day
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }

    // How many days in a row (1 = one day); each day has the same hours as the first
    public int Days { get; set; } = 1;

    public DateTime CreatedUtc { get; set; }
}
