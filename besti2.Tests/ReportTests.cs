using besti2.Application.Invites;
using besti2.Application.Reports;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using besti2.Infrastructure.Services.Invites;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// "Rapporter" on reviews and messages, "Blokker" in the BESTI-chat (Google Play rules for user content)
public class ReportTests
{
    private static readonly Guid KlippOgStil = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherBusiness = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Herreklipp = new("a1111111-0000-0000-0000-000000000002");
    private static readonly DateTime Now = new(2030, 1, 7, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FutureMondayAt10 = new(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc);

    private static async Task<AppDbContext> CreateSeededDbAsync()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        db.Users.AddRange(
            new AppUser { Id = "kari", UserName = "kari@test.example", Email = "kari@test.example", FullName = "Kari Nordmann" },
            new AppUser { Id = "ola", UserName = "ola@test.example", Email = "ola@test.example", FullName = "Ola Hansen" },
            new AppUser { Id = "per", UserName = "per@test.example", Email = "per@test.example", FullName = "Per Olsen" },
            new AppUser
            {
                Id = "eier", UserName = "eier@test.example", Email = "eier@test.example", FullName = "Eier",
                BusinessId = KlippOgStil, EmailConfirmed = true
            });
        // A group of three needs three free employees (the seed has two)
        db.Employees.Add(new Employee { Id = Guid.NewGuid(), Name = "Mona", LastName = "Lie", BusinessId = KlippOgStil });
        await db.SaveChangesAsync();
        return db;
    }

    private static ReportService Reports(AppDbContext db, FakeEmailService? mail = null) =>
        new(db, mail ?? new FakeEmailService(), NullLogger<ReportService>.Instance, "post@test.example",
            "https://bestiapp.no");

    private static InviteService Invites(AppDbContext db) =>
        new(db, new FakeEmailService(), NullLogger<InviteService>.Instance);

    private static async Task<Booking> AddBookingAsync(AppDbContext db, string customerUserId = "kari")
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            StartUtc = Now.AddDays(1),
            EndUtc = Now.AddDays(1).AddMinutes(30),
            CreatedUtc = Now,
            CustomerName = "Kari Nordmann",
            CustomerPhone = "+4790000000",
            CustomerEmail = "kari@test.example",
            CustomerUserId = customerUserId,
            Status = BookingStatus.Bekreftet,
            ServiceId = Herreklipp,
            EmployeeId = new Guid("b1111111-0000-0000-0000-000000000001")
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        return booking;
    }

    private static async Task<Review> AddReviewAsync(AppDbContext db)
    {
        var booking = await AddBookingAsync(db, "ola");
        var review = new Review
        {
            Id = Guid.NewGuid(), BookingId = booking.Id, BusinessId = KlippOgStil, CustomerUserId = "ola",
            CustomerName = "Ola", Stars = 1, Comment = "Stygt ord her", CreatedUtc = Now
        };
        db.Reviews.Add(review);
        await db.SaveChangesAsync();
        return review;
    }

    private static async Task<BookingMessage> AddMessageAsync(AppDbContext db, Booking booking, bool fromBusiness,
        string text)
    {
        var message = new BookingMessage
        {
            Id = Guid.NewGuid(), BookingId = booking.Id, FromBusiness = fromBusiness, Text = text, CreatedUtc = Now
        };
        db.BookingMessages.Add(message);
        await db.SaveChangesAsync();
        return message;
    }

    // A BESTI sammen group: Kari invited, Ola joined; Per has only the link
    private static async Task<string> GroupWithOlaAsync(AppDbContext db)
    {
        var token = (await Invites(db).CreateAsync(new CreateInviteRequest(Herreklipp, null, FutureMondayAt10,
            "912 34 567", "HverSelv", 30, "Vi kommer sammen", Persons: 3, OrganizerJoins: true), "kari")).Token!;
        Assert.Equal(InviteOutcome.Accepted,
            (await Invites(db).AcceptAsync(token, "ola", new AcceptInviteRequest("91234567"))).Outcome);
        return token;
    }

    // check if a review report is saved with a copy of the text, e-mailed to BESTI and listed in /admin
    [Fact]
    public async Task ReportReview_SavedMailedAndListed()
    {
        await using var db = await CreateSeededDbAsync();
        var review = await AddReviewAsync(db);
        var mail = new FakeEmailService();

        Assert.Null(await Reports(db, mail).ReportAsync("kari", "kari@test.example", null,
            new ReportRequest("vurdering", review.Id, "trakassering", " Hets mot ansatte "), Now));

        var sent = Assert.Single(mail.Sent);
        Assert.Equal("post@test.example", sent.To);
        Assert.Contains("Stygt ord her", sent.Body);
        Assert.Contains("Trakassering eller hets", sent.Body);
        Assert.Contains("https://bestiapp.no/admin/rapporter", sent.Body);
        var item = Assert.Single(await Reports(db).GetForAdminAsync());
        Assert.Equal("Vurdering", item.Kind);
        Assert.Equal("Hets mot ansatte", item.Details);
        Assert.Contains("ola@test.example", item.AuthorLabel);
        Assert.Equal("Klipp & Stil Frisør", item.BusinessName);
        Assert.NotNull(item.Link);
    }

    // check if a wrong reason, a missing target and a second report of the same thing are handled
    [Fact]
    public async Task Report_ValidatesAndIgnoresDuplicates()
    {
        await using var db = await CreateSeededDbAsync();
        var review = await AddReviewAsync(db);
        var mail = new FakeEmailService();
        var reports = Reports(db, mail);

        Assert.NotNull(await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", review.Id, "noe", null), Now));
        Assert.NotNull(await reports.ReportAsync("kari", "k", null, new ReportRequest("ukjent", review.Id, "spam", null), Now));
        Assert.NotNull(await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", Guid.NewGuid(), "spam", null), Now));
        Assert.NotNull(await reports.ReportAsync("kari", "k", null,
            new ReportRequest("vurdering", review.Id, "spam", new string('x', 501)), Now));
        Assert.Null(await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", review.Id, "spam", null), Now));
        Assert.Null(await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", review.Id, "spam", null), Now));

        Assert.Single(db.ContentReports);
        Assert.Single(mail.Sent);
    }

    // check if one person can send at most 10 reports a day
    [Fact]
    public async Task Report_MaxTenADay()
    {
        await using var db = await CreateSeededDbAsync();
        var reports = Reports(db);
        for (var i = 0; i < 10; i++)
        {
            var review = await AddReviewAsync(db);
            Assert.Null(await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", review.Id, "spam", null), Now));
        }

        var last = await AddReviewAsync(db);
        Assert.NotNull(await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", last.Id, "spam", null), Now));
    }

    // check if visit messages can only be reported by the other side of that visit
    [Fact]
    public async Task ReportMessage_OnlyTheOtherSideOfTheVisit()
    {
        await using var db = await CreateSeededDbAsync();
        var booking = await AddBookingAsync(db);
        var fromBusiness = await AddMessageAsync(db, booking, true, "Frekk melding fra salongen");
        var fromCustomer = await AddMessageAsync(db, booking, false, "Frekk melding fra kunden");
        var reports = Reports(db);

        // Not my visit, my own message, another business
        Assert.NotNull(await reports.ReportAsync("ola", "o", null, new ReportRequest("melding", fromBusiness.Id, "annet", null), Now));
        Assert.NotNull(await reports.ReportAsync("kari", "k", null, new ReportRequest("melding", fromCustomer.Id, "annet", null), Now));
        Assert.NotNull(await reports.ReportAsync("eier", "e", OtherBusiness, new ReportRequest("melding", fromCustomer.Id, "annet", null), Now));

        Assert.Null(await reports.ReportAsync("kari", "k", null, new ReportRequest("melding", fromBusiness.Id, "annet", null), Now));
        Assert.Null(await reports.ReportAsync("eier", "e", KlippOgStil, new ReportRequest("melding", fromCustomer.Id, "trakassering", null), Now));

        var list = await reports.GetForAdminAsync();
        Assert.Equal(2, list.Count);
        Assert.Contains(list, r => r.AuthorLabel == "Bedriften" && r.ContentText == "Frekk melding fra salongen");
        Assert.Contains(list, r => r.AuthorLabel.Contains("kari@test.example") && r.Link is null);
    }

    // check if BESTI removing the content hides the review, deletes a message and closes all reports about it
    [Fact]
    public async Task RemoveContent_HidesReviewAndDeletesMessage()
    {
        await using var db = await CreateSeededDbAsync();
        var review = await AddReviewAsync(db);
        var booking = await AddBookingAsync(db);
        var message = await AddMessageAsync(db, booking, true, "Slett meg");
        var reports = Reports(db);
        await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", review.Id, "spam", null), Now);
        await reports.ReportAsync("per", "p", null, new ReportRequest("vurdering", review.Id, "falsk", null), Now);
        await reports.ReportAsync("kari", "k", null, new ReportRequest("melding", message.Id, "spam", null), Now);

        var reviewReport = (await reports.GetForAdminAsync()).First(r => r.Kind == "Vurdering");
        Assert.True(await reports.RemoveContentAsync(reviewReport.Id, Now));
        var messageReport = (await reports.GetForAdminAsync()).First(r => r.Kind != "Vurdering");
        Assert.True(await reports.RemoveContentAsync(messageReport.Id, Now));

        Assert.NotNull((await db.Reviews.FindAsync(review.Id))!.HiddenUtc);
        Assert.Empty(db.BookingMessages);
        Assert.All(await reports.GetForAdminAsync(), r =>
        {
            Assert.NotNull(r.HandledUtc);
            Assert.NotNull(r.ContentRemovedUtc);
            Assert.Null(r.Link);
        });
        // A hidden review cannot be reported again
        Assert.NotNull(await reports.ReportAsync("ola", "o", null, new ReportRequest("vurdering", review.Id, "spam", null), Now));
    }

    // check if handled reports are deleted after 180 days, open ones never
    [Fact]
    public async Task DeleteOld_OnlyHandledAfter180Days()
    {
        await using var db = await CreateSeededDbAsync();
        var reports = Reports(db);
        var first = await AddReviewAsync(db);
        var second = await AddReviewAsync(db);
        await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", first.Id, "spam", null), Now);
        await reports.ReportAsync("kari", "k", null, new ReportRequest("vurdering", second.Id, "spam", null), Now);
        var handled = (await reports.GetForAdminAsync())[0];
        await reports.SetHandledAsync(handled.Id, true, Now);

        Assert.Equal(0, await reports.DeleteOldAsync(Now.AddDays(179)));
        Assert.Equal(1, await reports.DeleteOldAsync(Now.AddDays(181)));
        Assert.Single(db.ContentReports);
    }

    // check if a BESTI-chat line can be reported by others in the chat, but not by outsiders or the writer
    [Fact]
    public async Task ReportChatLine_OnlyOthersInTheChat()
    {
        await using var db = await CreateSeededDbAsync();
        var token = await GroupWithOlaAsync(db);
        await Invites(db).SendMessageAsync(token, "ola", new SendInviteMessageRequest("Dumme greier"));
        var line = (await Invites(db).GetAsync(token, "kari"))!.Chat!.Single();
        var reports = Reports(db);

        Assert.NotNull(await reports.ReportAsync("per", "p", null, new ReportRequest("sammen", line.Id, "spam", null), Now));
        Assert.NotNull(await reports.ReportAsync("ola", "o", null, new ReportRequest("sammen", line.Id, "spam", null), Now));
        Assert.NotNull(await reports.ReportAsync("eier", "e", KlippOgStil, new ReportRequest("sammen", line.Id, "spam", null), Now));
        Assert.Null(await reports.ReportAsync("kari", "k", null, new ReportRequest("sammen", line.Id, "trakassering", null), Now));

        var item = Assert.Single(await reports.GetForAdminAsync());
        Assert.Equal("BESTI-chat", item.Kind);
        Assert.Contains("ola@test.example", item.AuthorLabel);
        Assert.Null(item.BusinessName);
        Assert.True(await reports.RemoveContentAsync(item.Id, Now));
        Assert.Empty((await Invites(db).GetAsync(token, "kari"))!.Chat!);
    }

    // check if blocking hides the person's lines and bells for the blocker only, and can be undone
    [Fact]
    public async Task Block_HidesLinesAndBellsForTheBlocker()
    {
        await using var db = await CreateSeededDbAsync();
        var token = await GroupWithOlaAsync(db);
        await Invites(db).SendMessageAsync(token, "ola", new SendInviteMessageRequest("Hei alle"));
        var line = (await Invites(db).GetAsync(token, "kari"))!.Chat!.Single();
        var reports = Reports(db);

        Assert.Equal(BlockOutcome.NotFound, await reports.BlockAsync("per", line.Id, Now));
        Assert.Equal(BlockOutcome.Invalid, await reports.BlockAsync("ola", line.Id, Now));
        Assert.Equal(BlockOutcome.Done, await reports.BlockAsync("kari", line.Id, Now));
        Assert.Equal(BlockOutcome.Done, await reports.BlockAsync("kari", line.Id, Now));
        Assert.Single(db.UserBlocks);

        var forKari = (await Invites(db).GetAsync(token, "kari"))!;
        Assert.Empty(forKari.Chat!);
        var blocked = Assert.Single(forKari.Blocked!);
        Assert.Equal("Ola", blocked.Name);
        // Ola still sees his own line and is not told
        Assert.Single((await Invites(db).GetAsync(token, "ola"))!.Chat!);
        Assert.Empty((await Invites(db).GetAsync(token, "ola"))!.Blocked!);

        // A new line from Ola rings no bell for Kari
        var bellsBefore = db.Notifications.Count(n => n.UserId == "kari");
        await Invites(db).SendMessageAsync(token, "ola", new SendInviteMessageRequest("Hallo?"));
        Assert.Equal(bellsBefore, db.Notifications.Count(n => n.UserId == "kari"));

        Assert.False(await reports.UnblockAsync("ola", blocked.Id));
        Assert.True(await reports.UnblockAsync("kari", blocked.Id));
        Assert.Equal(2, (await Invites(db).GetAsync(token, "kari"))!.Chat!.Count);
    }
}
