namespace besti2.Application.BookingChat;

public interface IBookingChatService
{
    // Opening the chat marks what the other side wrote as read. null = not this customer's visit
    Task<BookingChatDto?> GetForCustomerAsync(string userId, Guid bookingId,
        CancellationToken cancellationToken = default);

    // null = not this business's visit, or a visit without a customer account (nobody to write to)
    Task<BookingChatDto?> GetForBusinessAsync(Guid businessId, Guid bookingId,
        CancellationToken cancellationToken = default);

    // photo = an optional picture (PNG, JPG or WebP, saved as WebP)
    Task<SendMessageResult> SendAsCustomerAsync(string userId, Guid bookingId, string? text, Stream? photo,
        long photoLength, CancellationToken cancellationToken = default);

    Task<SendMessageResult> SendAsBusinessAsync(Guid businessId, Guid bookingId, string? text, Stream? photo,
        long photoLength, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UnreadMessagesDto>> GetUnreadForCustomerAsync(string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UnreadMessagesDto>> GetUnreadForBusinessAsync(Guid businessId,
        CancellationToken cancellationToken = default);

    // The e-mail when a message was not read in time; returns how many e-mails went out
    Task<int> SendUnreadEmailsAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
}
