using System.Web;
using besti2.Application.Accounts;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

// Account and booking in one step: sign up under the chosen time, the e-mail link books it
public class SignupBookingTests
{
    private static readonly Guid Service = new("a1111111-0000-0000-0000-000000000002");
    private static readonly Guid Employee = new("b1111111-0000-0000-0000-000000000001");
    // Monday 5 Jan 2099, 10:00 in Oslo
    private static readonly DateTime FutureMondayAt10 = new(2099, 1, 5, 9, 0, 0, DateTimeKind.Utc);

    private sealed record Setup(
        SignupBookingService Signup,
        CustomerAccountService Accounts,
        UserManager<AppUser> Users,
        AppDbContext Db,
        FakeEmailService Email,
        Action<DateTime> SetNow);

    private static async Task<Setup> CreateAsync()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(dbName));
        services.AddIdentityCore<AppUser>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddTokenProvider<EmailTokenProvider<AppUser>>(TokenOptions.DefaultProvider);
        var provider = services.BuildServiceProvider();
        var db = provider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        var users = provider.GetRequiredService<UserManager<AppUser>>();
        var email = new FakeEmailService();
        var accounts = new CustomerAccountService(users, email, "http://localhost:3000",
            new MailLimiter(cooldown: TimeSpan.Zero));
        var bookings = new BookingService(db, email, NullLogger<BookingService>.Instance);
        var now = DateTime.UtcNow;
        var signup = new SignupBookingService(users, accounts, bookings, () => now);
        return new Setup(signup, accounts, users, db, email, value => now = value);
    }

    private static RegisterAndBookRequest Kari(DateTime? start = null) => new(
        "Kari Nordmann", "kari@test.example", "Test123!", "912 34 567", "klipp-og-stil", Service, Employee,
        start ?? FutureMondayAt10, Note: "Kort hår");

    // The id and code from the link in the last mail, like the web page sends them
    private static ConfirmEmailRequest LinkFrom(FakeEmailService email)
    {
        var body = email.Sent.Last().Body;
        var url = new Uri(body.Split('\n').First(line => line.Contains("/bekreft-epost?")).Trim());
        var query = HttpUtility.ParseQueryString(url.Query);
        return new ConfirmEmailRequest(query["id"]!, query["kode"]!);
    }

    // check if signing up under a time makes an unconfirmed account, remembers the time and books nothing yet
    [Fact]
    public async Task RegisterAndHold_RemembersTimeButBooksNothing()
    {
        var s = await CreateAsync();

        var error = await s.Signup.RegisterAndHoldAsync(Kari());

        Assert.Null(error);
        var user = await s.Users.FindByEmailAsync("kari@test.example");
        Assert.NotNull(user);
        Assert.False(user.EmailConfirmed);
        Assert.NotNull(user.PendingBookingJson);
        Assert.Equal("912 34 567", user.PhoneNumber);
        Assert.Empty(s.Db.Bookings.Where(b => b.CustomerUserId == user.Id));
        Assert.Equal("Bekreft e-posten for å fullføre bestillingen", s.Email.Sent.Last().Subject);
    }

    // check if the e-mail link books the remembered time with the name and phone from the sign-up
    [Fact]
    public async Task ConfirmThenComplete_BooksTheTime()
    {
        var s = await CreateAsync();
        await s.Signup.RegisterAndHoldAsync(Kari());
        var link = LinkFrom(s.Email);

        Assert.True(await s.Accounts.ConfirmEmailAsync(link));
        var result = await s.Signup.CompleteAsync(link.UserId);

        Assert.NotNull(result);
        Assert.Equal("Created", result.Outcome);
        Assert.Equal("klipp-og-stil", result.BusinessSlug);
        var booking = await s.Db.Bookings.SingleAsync(b => b.CustomerUserId == link.UserId);
        Assert.Equal("Kari Nordmann", booking.CustomerName);
        Assert.Equal("912 34 567", booking.CustomerPhone);
        Assert.Equal(FutureMondayAt10, booking.StartUtc);
        Assert.Null((await s.Users.FindByIdAsync(link.UserId))!.PendingBookingJson);
    }

    // check if a second click on the same link never books twice
    [Fact]
    public async Task Complete_Twice_BooksOnce()
    {
        var s = await CreateAsync();
        await s.Signup.RegisterAndHoldAsync(Kari());
        var link = LinkFrom(s.Email);
        await s.Accounts.ConfirmEmailAsync(link);

        await s.Signup.CompleteAsync(link.UserId);
        var second = await s.Signup.CompleteAsync(link.UserId);

        Assert.Null(second);
        Assert.Single(s.Db.Bookings.Where(b => b.CustomerUserId == link.UserId));
    }

    // check if a time someone else booked meanwhile gives SlotTaken (and the account still works)
    [Fact]
    public async Task Complete_SlotTakenMeanwhile_SaysSo()
    {
        var s = await CreateAsync();
        await s.Signup.RegisterAndHoldAsync(Kari());
        var link = LinkFrom(s.Email);
        var bookings = new BookingService(s.Db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        await bookings.CreateAsync(new(Service, Employee, FutureMondayAt10, "Ola", "+4790000000", "ola@test.example",
            false), "someone-else");

        await s.Accounts.ConfirmEmailAsync(link);
        var result = await s.Signup.CompleteAsync(link.UserId);

        Assert.Equal("SlotTaken", result?.Outcome);
        Assert.Empty(s.Db.Bookings.Where(b => b.CustomerUserId == link.UserId));
    }

    // check if a time remembered more than 48 hours ago is not booked any more
    [Fact]
    public async Task Complete_After48Hours_Expired()
    {
        var s = await CreateAsync();
        await s.Signup.RegisterAndHoldAsync(Kari());
        var link = LinkFrom(s.Email);
        s.SetNow(DateTime.UtcNow.AddHours(49));

        await s.Accounts.ConfirmEmailAsync(link);
        var result = await s.Signup.CompleteAsync(link.UserId);

        Assert.Equal("Expired", result?.Outcome);
        Assert.Empty(s.Db.Bookings.Where(b => b.CustomerUserId == link.UserId));
    }

    // check if a wrong phone is refused before any account is made
    [Fact]
    public async Task RegisterAndHold_BadPhone_NoAccount()
    {
        var s = await CreateAsync();

        var error = await s.Signup.RegisterAndHoldAsync(Kari() with { Phone = "123" });

        Assert.Equal("Oppgi et gyldig telefonnummer, f.eks. 912 34 567.", error);
        Assert.Null(await s.Users.FindByEmailAsync("kari@test.example"));
    }

    // check if a customer who already has a confirmed account is told to log in (no business-account text)
    [Fact]
    public async Task RegisterAndHold_ExistingAccount_Refused()
    {
        var s = await CreateAsync();
        await s.Users.CreateAsync(new AppUser
            { UserName = "kari@test.example", Email = "kari@test.example", EmailConfirmed = true }, "Test123!");

        var error = await s.Signup.RegisterAndHoldAsync(Kari());

        Assert.Equal(SignupBookingService.ExistingAccountMessage, error);
        Assert.Null((await s.Users.FindByEmailAsync("kari@test.example"))!.PendingBookingJson);
    }

    // check if a business owner's e-mail still gets the normal "in use" message
    [Fact]
    public async Task RegisterAndHold_BusinessEmail_InUse()
    {
        var s = await CreateAsync();
        await s.Users.CreateAsync(new AppUser
        {
            UserName = "kari@test.example", Email = "kari@test.example", EmailConfirmed = true,
            BusinessId = new Guid("11111111-1111-1111-1111-111111111111")
        }, "Test123!");

        var error = await s.Signup.RegisterAndHoldAsync(Kari());

        Assert.NotNull(error);
        Assert.Contains("allerede i bruk", error);
    }

    // check if "Velg en ny tid" gets the extra services back when the time was taken meanwhile
    [Fact]
    public async Task Complete_SlotTaken_KeepsExtraServices()
    {
        var s = await CreateAsync();
        var extra = new Guid("a1111111-0000-0000-0000-000000000001");
        await s.Signup.RegisterAndHoldAsync(Kari() with { ExtraServiceIds = [extra] });
        var link = LinkFrom(s.Email);
        var bookings = new BookingService(s.Db, new FakeEmailService(), NullLogger<BookingService>.Instance);
        await bookings.CreateAsync(new(Service, Employee, FutureMondayAt10, "Ola", "+4790000000", "ola@test.example",
            false), "someone-else");

        await s.Accounts.ConfirmEmailAsync(link);
        var result = await s.Signup.CompleteAsync(link.UserId);

        Assert.Equal("SlotTaken", result?.Outcome);
        Assert.Equal([extra], result?.ExtraServiceIds);
    }
}
