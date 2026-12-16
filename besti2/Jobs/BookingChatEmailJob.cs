using besti2.Application.BookingChat;
using besti2.Infrastructure.Services;

namespace besti2.Jobs;

// "Meldinger": every 5 minutes, an e-mail about messages nobody has read for 15 minutes
public class BookingChatEmailJob(IServiceScopeFactory scopeFactory, ILogger<BookingChatEmailJob> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        try
        {
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var chat = scope.ServiceProvider.GetRequiredService<IBookingChatService>();
                    var sent = await chat.SendUnreadEmailsAsync(DateTime.UtcNow, stoppingToken);
                    if (sent > 0)
                    {
                        logger.LogInformation("Sent {Count} e-mails about unread messages", sent);
                    }
                    JobHeartbeats.Ran("Meldinger", true);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    JobHeartbeats.Ran("Meldinger", false);
                    logger.LogError(ex, "Sending e-mails about unread messages failed");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The API is stopping
        }
    }
}
