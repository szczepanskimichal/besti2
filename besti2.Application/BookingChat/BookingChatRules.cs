namespace besti2.Application.BookingChat;

public static class BookingChatRules
{
    public const int MaxMessageLength = 500;

    // The chat stays open this long after the visit ends, then it can only be read
    public const int OpenDaysAfterVisit = 7;

    // One chat should not turn into a long thread: talk on the phone instead
    public const int MaxMessagesPerBooking = 200;

    // Not read after this long: the other side gets an e-mail
    public const int EmailAfterMinutes = 15;

    // ...but at most one e-mail per booking and direction in this time
    public const int EmailQuietMinutes = 60;

    // Ready lines for the customer (one tap), and for the business
    public static readonly string[] CustomerQuickReplies =
    [
        "Jeg er 10 min forsinket",
        "Kan vi flytte timen?",
        "Jeg sender et bilde av hva jeg ønsker",
        "Takk for sist!"
    ];

    public static readonly string[] BusinessQuickReplies =
    [
        "Takk, vi ses!",
        "Ingen problem, vi venter på deg",
        "Ring oss gjerne, så finner vi en ny tid",
        "Fint bilde, det får vi til!"
    ];

    // Open from the booking until 7 days after the visit, and not for a cancelled visit
    public static bool IsOpen(DateTime endUtc, bool cancelled, DateTime nowUtc) =>
        !cancelled && nowUtc <= endUtc.AddDays(OpenDaysAfterVisit);
}
