namespace besti2.Application.BookingChat;

// One message as the viewer sees it: Mine = written by the viewer's side
public record BookingMessageDto(Guid Id, bool Mine, string Text, string? PhotoUrl, DateTime CreatedUtc, bool Read);

// The chat of one visit, for the customer (Min BESTI) or the business (panel)
public record BookingChatDto(
    Guid BookingId,
    string BusinessName,
    string BusinessSlug,
    string CustomerName,
    string ServiceName,
    string EmployeeName,
    DateTime StartUtc,
    string Status,
    bool Open,
    // Why it is closed: "avlyst" or "utlopt"; null while open
    string? ClosedReason,
    IReadOnlyList<string> QuickReplies,
    IReadOnlyList<BookingMessageDto> Messages);

// Unread messages per visit (the badge on the visit card); only visits with at least one
public record UnreadMessagesDto(Guid BookingId, int Count);

public enum SendMessageOutcome { Sent, NotFound, Closed, Invalid, TooMany }

public record SendMessageResult(SendMessageOutcome Outcome, string? Error = null);
