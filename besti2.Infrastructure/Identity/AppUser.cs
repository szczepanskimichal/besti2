using Microsoft.AspNetCore.Identity;

namespace besti2.Infrastructure.Identity;

public class AppUser : IdentityUser
{
    public Guid? BusinessId { get; set; }

    // Customer's full name; business owners leave it empty
    public string? FullName { get; set; }

    // When the account was made (accounts from before this was saved have none)
    public DateTime? CreatedUtc { get; set; }

    // "Varsler" settings of a customer: no reminder e-mail the day before, no "Om 2 timer" notice
    public bool ReminderEmailOff { get; set; }
    public bool SoonNoticeOff { get; set; }

    // "Tips en venn": the customer's own code in the share link (/{slug}?tips=CODE); made the first time
    public string? TipsCode { get; set; }

    // Signed up right under a chosen time: the booking waits here (as JSON) until the e-mail link is clicked,
    // then it is made and these are emptied. Old ones are ignored after 48 hours
    public string? PendingBookingJson { get; set; }
    public DateTime? PendingBookingUtc { get; set; }
}
