using besti2.Application.BookingChat;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace besti2.Tests;

// "Meldinger" on a visit: only the customer and the business, open until 7 days after, bell + e-mail if unread
public class BookingChatTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherBusiness = new("22222222-2222-2222-2222-222222222222");

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        db.Users.Add(new AppUser
        {
            Id = "eier", UserName = "eier@test.example", Email = "eier@test.example", EmailConfirmed = true,
            BusinessId = KlippOgStil
        });
        await db.SaveChangesAsync();
        return db;
    }

    private static async Task<Booking> AddBookingAsync(AppDbContext db, DateTime startUtc,
        BookingStatus status = BookingStatus.Bekreftet, string? customerUserId = "kunde-1")
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            StartUtc = startUtc,
            EndUtc = startUtc.AddMinutes(30),
            CreatedUtc = DateTime.UtcNow,
            CustomerName = "Kari Nordmann",
            CustomerPhone = "+4790000000",
            CustomerEmail = "kari@test.example",
            CustomerUserId = customerUserId,
            Status = status,
            ServiceId = new Guid("a1111111-0000-0000-0000-000000000002"),
            EmployeeId = new Guid("b1111111-0000-0000-0000-000000000001")
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        return booking;
    }

    private static BookingChatService Chat(AppDbContext db, FakeEmailService? mail = null) =>
        new(db, mail ?? new FakeEmailService(), "https://bestiapp.no");

    // check if the customer's message reaches the business: chat, unread badge and one bell for the business
    [Fact]
    public async Task CustomerWrites_BusinessSeesItWithBellAndBadge()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1));
        var chat = Chat(db);

        var result = await chat.SendAsCustomerAsync("kunde-1", booking.Id, "  Jeg er 10 min forsinket  ", null, 0);
        await chat.SendAsCustomerAsync("kunde-1", booking.Id, "Beklager!", null, 0);

        Assert.Equal(SendMessageOutcome.Sent, result.Outcome);
        var unread = await chat.GetUnreadForBusinessAsync(KlippOgStil);
        Assert.Equal(2, Assert.Single(unread).Count);
        // A quick second message does not ring the bell again
        var bell = Assert.Single(await db.Notifications.ToListAsync());
        Assert.Equal(KlippOgStil, bell.BusinessId);
        Assert.Equal($"/panel/meldinger/{booking.Id}", bell.Link);
        Assert.Contains("Kari: «Jeg er 10 min forsinket»", bell.Text);

        var seen = await chat.GetForBusinessAsync(KlippOgStil, booking.Id);

        Assert.NotNull(seen);
        Assert.Equal(["Jeg er 10 min forsinket", "Beklager!"], seen.Messages.Select(m => m.Text));
        Assert.All(seen.Messages, m => Assert.False(m.Mine));
        Assert.True(seen.Open);
        Assert.Empty(await chat.GetUnreadForBusinessAsync(KlippOgStil));
        Assert.NotNull((await db.Notifications.SingleAsync()).ReadUtc);
    }

    // check if the business's answer goes to the customer's bell, and the customer sees it as not mine
    [Fact]
    public async Task BusinessAnswers_CustomerGetsBell()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1));
        var chat = Chat(db);

        var result = await chat.SendAsBusinessAsync(KlippOgStil, booking.Id, "Ingen problem, vi venter på deg", null, 0);
        var view = await chat.GetForCustomerAsync("kunde-1", booking.Id);

        Assert.Equal(SendMessageOutcome.Sent, result.Outcome);
        var bell = Assert.Single(await db.Notifications.ToListAsync());
        Assert.Equal("kunde-1", bell.UserId);
        Assert.Equal($"/min-besti/meldinger/{booking.Id}", bell.Link);
        Assert.Contains("Klipp & Stil Frisør", bell.Text);
        Assert.NotNull(view);
        Assert.False(Assert.Single(view.Messages).Mine);
        Assert.Equal(BookingChatRules.CustomerQuickReplies, view.QuickReplies);
    }

    // check if nobody else can read or write: another customer, another business, a walk-in without account
    [Fact]
    public async Task Strangers_GetNotFound()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1));
        var walkIn = await AddBookingAsync(db, DateTime.UtcNow.AddDays(2), customerUserId: null);
        var chat = Chat(db);

        Assert.Null(await chat.GetForCustomerAsync("kunde-2", booking.Id));
        Assert.Null(await chat.GetForBusinessAsync(OtherBusiness, booking.Id));
        Assert.Null(await chat.GetForBusinessAsync(KlippOgStil, walkIn.Id));
        Assert.Equal(SendMessageOutcome.NotFound,
            (await chat.SendAsCustomerAsync("kunde-2", booking.Id, "Hei", null, 0)).Outcome);
        Assert.Equal(SendMessageOutcome.NotFound,
            (await chat.SendAsBusinessAsync(OtherBusiness, booking.Id, "Hei", null, 0)).Outcome);
        Assert.Empty(await db.BookingMessages.ToListAsync());
    }

    // check if the chat closes 7 days after the visit and for a cancelled visit, but can still be read
    [Fact]
    public async Task Closed_AfterSevenDaysOrCancelled()
    {
        await using var db = await CreateSeededDbAsync();
        var old = await AddBookingAsync(db, DateTime.UtcNow.AddDays(-8));
        var recent = await AddBookingAsync(db, DateTime.UtcNow.AddDays(-6));
        var cancelled = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1), BookingStatus.Avlyst);
        var chat = Chat(db);

        Assert.Equal(SendMessageOutcome.Closed,
            (await chat.SendAsCustomerAsync("kunde-1", old.Id, "Takk for sist!", null, 0)).Outcome);
        Assert.Equal(SendMessageOutcome.Sent,
            (await chat.SendAsCustomerAsync("kunde-1", recent.Id, "Takk for sist!", null, 0)).Outcome);
        Assert.Equal(SendMessageOutcome.Closed,
            (await chat.SendAsBusinessAsync(KlippOgStil, cancelled.Id, "Hei", null, 0)).Outcome);
        var view = await chat.GetForCustomerAsync("kunde-1", old.Id);
        Assert.False(view!.Open);
        Assert.Equal("utlopt", view.ClosedReason);
        Assert.Equal("avlyst", (await chat.GetForCustomerAsync("kunde-1", cancelled.Id))!.ClosedReason);
    }

    // check if an empty or too long message is refused with a clear message
    [Fact]
    public async Task EmptyOrTooLong_IsRefused()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1));
        var chat = Chat(db);

        var empty = await chat.SendAsCustomerAsync("kunde-1", booking.Id, "   ", null, 0);
        var tooLong = await chat.SendAsCustomerAsync("kunde-1", booking.Id,
            new string('a', BookingChatRules.MaxMessageLength + 1), null, 0);

        Assert.Equal(SendMessageOutcome.Invalid, empty.Outcome);
        Assert.Equal(SendMessageOutcome.Invalid, tooLong.Outcome);
        Assert.Contains("maks 500 tegn", tooLong.Error);
    }

    // check if an unread message gets one e-mail after 15 minutes, and no second one within the hour
    [Fact]
    public async Task Unread_GetsOneEmailAfterFifteenMinutes()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1));
        var mail = new FakeEmailService();
        var chat = Chat(db, mail);
        await chat.SendAsCustomerAsync("kunde-1", booking.Id, "Kan vi flytte timen?", null, 0);
        var now = DateTime.UtcNow;

        Assert.Equal(0, await chat.SendUnreadEmailsAsync(now.AddMinutes(5)));
        Assert.Equal(1, await chat.SendUnreadEmailsAsync(now.AddMinutes(16)));
        await chat.SendAsCustomerAsync("kunde-1", booking.Id, "Hallo?", null, 0);
        Assert.Equal(0, await chat.SendUnreadEmailsAsync(now.AddMinutes(40)));

        var sent = Assert.Single(mail.Sent);
        Assert.Equal("eier@test.example", sent.To);
        Assert.Equal("Ny melding fra Kari Nordmann", sent.Subject);
        Assert.Contains("«Kan vi flytte timen?»", sent.Body);
        Assert.Contains($"https://bestiapp.no/panel/meldinger/{booking.Id}", sent.Body);
    }

    // check if a message that was read in time never becomes an e-mail
    [Fact]
    public async Task Read_GetsNoEmail()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db, DateTime.UtcNow.AddDays(1));
        var mail = new FakeEmailService();
        var chat = Chat(db, mail);
        await chat.SendAsBusinessAsync(KlippOgStil, booking.Id, "Takk, vi ses!", null, 0);

        await chat.GetForCustomerAsync("kunde-1", booking.Id);

        Assert.Equal(0, await chat.SendUnreadEmailsAsync(DateTime.UtcNow.AddHours(1)));
        Assert.Empty(mail.Sent);
    }

    // check if the messages go with the 3-year clean-up of old visits
    [Fact]
    public async Task Anonymizer_DeletesOldMessages()
    {
        await using var db = await CreateSeededDbAsync();
        var old = await AddBookingAsync(db, DateTime.UtcNow.AddYears(-4));
        var recent = await AddBookingAsync(db, DateTime.UtcNow.AddDays(-1));
        db.BookingMessages.AddRange(
            new BookingMessage { Id = Guid.NewGuid(), BookingId = old.Id, Text = "Gammel", CreatedUtc = old.StartUtc },
            new BookingMessage { Id = Guid.NewGuid(), BookingId = recent.Id, Text = "Ny", CreatedUtc = recent.StartUtc });
        await db.SaveChangesAsync();

        await new BookingAnonymizer(db).AnonymizeOldBookingsAsync(DateTime.UtcNow);

        Assert.Equal("Ny", (await db.BookingMessages.SingleAsync()).Text);
    }
}
