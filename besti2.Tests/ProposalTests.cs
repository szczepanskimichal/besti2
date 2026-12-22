using besti2.Application.Proposals;
using besti2.Infrastructure.Persistence;
using besti2.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace besti2.Tests;

public class ProposalTests
{
    private static readonly DateTime Now = new(2030, 1, 7, 9, 0, 0, DateTimeKind.Utc);

    private static async Task<(AppDbContext Db, FakeEmailService Mail, ProposalService Service)> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var mail = new FakeEmailService();
        return (db, mail, new ProposalService(db, mail, NullLogger<ProposalService>.Instance, "post@test.example"));
    }

    // check "Få et forslag gratis": saved, e-mailed to BESTI, listed in admin, marked as handled
    [Fact]
    public async Task Send_SavesMailsAndListsInAdmin()
    {
        var (db, mail, service) = await CreateAsync();
        Assert.Null(await service.SendAsync(new ProposalRequestDto(" T-Beauty Hov ", "instagram.com/tbeauty",
            "923 609 016", "post@tbeauty.example", "for-bedrifter"), Now));

        var sent = Assert.Single(mail.Sent);
        Assert.Equal("post@test.example", sent.To);
        Assert.Contains("T-Beauty Hov", sent.Subject);
        Assert.Contains("instagram.com/tbeauty", sent.Body);
        var item = Assert.Single(await service.GetForAdminAsync());
        Assert.Equal("923609016", item.OrgNumber);
        Assert.Equal("for-bedrifter", item.Source);
        Assert.True(await service.SetHandledAsync(item.Id, true, Now));
        Assert.NotNull((await service.GetForAdminAsync())[0].HandledUtc);
        await db.DisposeAsync();
    }

    // check if a phone number works as contact, and wrong input is refused with a clear message
    [Fact]
    public async Task Send_ChecksFields()
    {
        var (_, mail, service) = await CreateAsync();
        Assert.Contains("navnet", await service.SendAsync(new ProposalRequestDto(" ", null, null, "912 34 567", null), Now));
        Assert.Contains("Instagram",
            await service.SendAsync(new ProposalRequestDto("Salong", null, null, "hei", null), Now));
        Assert.Null(await service.SendAsync(new ProposalRequestDto("Insta 1", null, null, "@t.beauty_hov", null), Now));
        Assert.Null(await service.SendAsync(new ProposalRequestDto("Insta 2", null, null,
            "https://www.instagram.com/tbeautyhov/", null), Now));
        Assert.Contains("Organisasjonsnummeret",
            await service.SendAsync(new ProposalRequestDto("Salong", null, "123", "912 34 567", null), Now));
        Assert.Null(await service.SendAsync(new ProposalRequestDto("Salong", null, null, "912 34 567", "ukjent"), Now));
        Assert.Null((await service.GetForAdminAsync())[0].Source); // unknown page names are not stored
        Assert.Equal(3, mail.Sent.Count);
    }

    // check if a robot (hidden field filled) and a double click do not fill the inbox
    [Fact]
    public async Task Send_RobotAndDoubleClick_SavedOnce()
    {
        var (_, mail, service) = await CreateAsync();
        Assert.Null(await service.SendAsync(new ProposalRequestDto("Spam", null, null, "a@b.example", null,
            Website: "http://spam.example"), Now));
        Assert.Empty(await service.GetForAdminAsync());

        var request = new ProposalRequestDto("Salong", null, null, "a@b.example", null);
        Assert.Null(await service.SendAsync(request, Now));
        Assert.Null(await service.SendAsync(request, Now.AddMinutes(1)));
        Assert.Single(await service.GetForAdminAsync());
        Assert.Single(mail.Sent);
    }

    // check if requests are deleted after 90 days
    [Fact]
    public async Task DeleteOld_After90Days()
    {
        var (_, _, service) = await CreateAsync();
        await service.SendAsync(new ProposalRequestDto("Gammel", null, null, "a@b.example", null), Now);
        await service.SendAsync(new ProposalRequestDto("Ny", null, null, "a@b.example", null), Now.AddDays(60));

        Assert.Equal(1, await service.DeleteOldAsync(Now.AddDays(ProposalRules.KeepDays + 1)));
        Assert.Equal("Ny", Assert.Single(await service.GetForAdminAsync()).BusinessName);
    }
}
