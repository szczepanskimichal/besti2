using besti2.Application.Courses;

namespace besti2.Endpoints.Panel;

public static class PanelCourseEndpoints
{
    public static void MapPanelCourseEndpoints(this RouteGroupBuilder group)
    {
        // Kurs: the dates of one service with everyone who has a place
        group.MapGet("/services/{serviceId:guid}/course-dates", async (Guid serviceId, PanelBusiness business,
            ICourseService courses, CancellationToken cancellationToken) =>
        {
            var dates = await courses.GetForPanelAsync(business.Id, serviceId, cancellationToken);
            return dates is null ? Results.NotFound() : Results.Ok(dates);
        });

        // "Legg til kursdato"
        group.MapPost("/services/{serviceId:guid}/course-dates", async (Guid serviceId,
            CreateCourseDateRequest request, PanelBusiness business, ICourseService courses,
            CancellationToken cancellationToken) =>
        {
            var result = await courses.CreateAsync(business.Id, serviceId, request, cancellationToken);
            if (result is null)
            {
                return Results.NotFound();
            }

            return result.Error is null
                ? Results.Created($"/api/panel/course-dates/{result.CourseDate!.Id}", result.CourseDate)
                : Results.BadRequest(new { message = result.Error });
        });

        // Only a date nobody has a place on (cancel the places first: the customers get the usual e-mail)
        group.MapDelete("/course-dates/{id:guid}", async (Guid id, PanelBusiness business, ICourseService courses,
            CancellationToken cancellationToken) =>
            await courses.DeleteAsync(business.Id, id, cancellationToken) switch
            {
                DeleteCourseDateOutcome.Deleted => Results.NoContent(),
                DeleteCourseDateOutcome.HasParticipants => Results.BadRequest(new
                    { message = "Noen har plass på denne datoen. Avlys plassene deres først." }),
                _ => Results.NotFound()
            });
    }
}
