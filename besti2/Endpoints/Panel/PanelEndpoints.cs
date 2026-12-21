namespace besti2.Endpoints.Panel;

public static class PanelEndpoints
{
    // Everything under /api/panel is for a logged-in business owner only (see PanelBusiness)
    public static void MapPanelEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/panel").RequireAuthorization(PanelBusiness.Policy);

        group.MapPanelBookingEndpoints();
        group.MapPanelBusinessEndpoints();
        group.MapPanelMediaEndpoints();
        group.MapPanelReviewEndpoints();
        group.MapPanelShareEndpoints();
        group.MapPanelCalendarFeedEndpoints();
        group.MapPanelStatsEndpoints();
        group.MapPanelLoyaltyEndpoints();
        group.MapPanelOfferEndpoints();
        group.MapPanelCustomerEndpoints();
        group.MapPanelStaffEndpoints();
        group.MapPanelMessageEndpoints();
        group.MapPanelFeedbackEndpoints();
        group.MapPanelReportEndpoints();
        group.MapPanelCourseEndpoints();
    }
}