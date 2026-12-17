using besti2.Application.Bookings;

namespace besti2.Application.Courses;

public static class CourseRules
{
    // The hours of every day of a course date: a weekend course Saturday 10-15 and Sunday 10-15 is two
    // stretches, so the employee is free on Saturday evening (Oslo time, also across a summer time change)
    public static IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)> DayStretches(DateTime startUtc, DateTime endUtc,
        int days)
    {
        var start = TimeZoneInfo.ConvertTimeFromUtc(startUtc, SlotCalculator.Oslo);
        var end = TimeZoneInfo.ConvertTimeFromUtc(endUtc, SlotCalculator.Oslo);
        var firstDay = DateOnly.FromDateTime(start);
        var fromTime = TimeOnly.FromDateTime(start);
        var toTime = TimeOnly.FromDateTime(end);
        return Enumerable.Range(0, Math.Max(days, 1))
            .Select(i => (SlotCalculator.ToUtc(firstDay.AddDays(i), fromTime),
                SlotCalculator.ToUtc(firstDay.AddDays(i), toTime)))
            .ToList();
    }
}
