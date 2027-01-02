using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Identity;
using besti2.Infrastructure.Services;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace besti2.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Every saved change to a notification rings that bell at once (see NotificationSignals and
    // /api/notifications/stream), wherever in the code the notification was written or read
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var bells = ChangeTracker.Entries<Notification>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => NotificationSignals.Key(e.Entity.UserId, e.Entity.BusinessId))
            .Distinct()
            .ToList();
        var added = ChangeTracker.Entries<Notification>().Any(e => e.State == EntityState.Added);
        var saved = await base.SaveChangesAsync(cancellationToken);
        foreach (var bell in bells)
        {
            NotificationSignals.Changed(bell);
        }
        // A new notification: the push job sends it to the phones at once (see PushSenderJob)
        if (added)
        {
            NotificationSignals.Added();
        }

        return saved;
    }

    public DbSet<Business> Businesses { get; set; } = null!;
    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<Service> Services { get; set; } = null!;
    public DbSet<Booking> Bookings { get; set; } = null!;

    public DbSet<OpeningHours> OpeningHours { get; set; } = null!;
    public DbSet<BusinessImage> BusinessImages { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;
    public DbSet<TimeOff> TimeOffs { get; set; } = null!;
    public DbSet<CourseDate> CourseDates { get; set; } = null!;
    public DbSet<Notification> Notifications { get; set; } = null!;
    public DbSet<OutboxEmail> OutboxEmails { get; set; } = null!;
    public DbSet<BookingInvite> BookingInvites { get; set; } = null!;
    public DbSet<InviteMessage> InviteMessages { get; set; } = null!;
    public DbSet<InviteReaction> InviteReactions { get; set; } = null!;
    public DbSet<WebPushSubscription> WebPushSubscriptions { get; set; } = null!;
    public DbSet<WaitlistEntry> WaitlistEntries { get; set; } = null!;
    public DbSet<RebookReminder> RebookReminders { get; set; } = null!;
    public DbSet<Favorite> Favorites { get; set; } = null!;
    public DbSet<LoyaltyRedemption> LoyaltyRedemptions { get; set; } = null!;
    public DbSet<CustomerNote> CustomerNotes { get; set; } = null!;
    public DbSet<ImportedCustomer> ImportedCustomers { get; set; } = null!;
    public DbSet<ReviewHelpful> ReviewHelpfuls { get; set; } = null!;
    public DbSet<AdminAction> AdminActions { get; set; } = null!;
    public DbSet<OfferConsent> OfferConsents { get; set; } = null!;
    public DbSet<OfferCampaign> OfferCampaigns { get; set; } = null!;
    public DbSet<BookingMessage> BookingMessages { get; set; } = null!;
    public DbSet<FriendTip> FriendTips { get; set; } = null!;
    public DbSet<BookingSeries> BookingSeries { get; set; } = null!;
    public DbSet<Feedback> Feedbacks { get; set; } = null!;
    public DbSet<ProposalRequest> ProposalRequests { get; set; } = null!;
    public DbSet<ContentReport> ContentReports { get; set; } = null!;
    public DbSet<UserBlock> UserBlocks { get; set; } = null!;
    public DbSet<BusinessSlugRedirect> BusinessSlugRedirects { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUser>(e =>
        {
            e.Property(x => x.TipsCode).HasMaxLength(12);
            e.Property(x => x.PendingBookingJson).HasMaxLength(4000);
            e.HasIndex(x => x.TipsCode).IsUnique().HasFilter("[TipsCode] IS NOT NULL");
        });

        modelBuilder.Entity<Business>(e =>
        {
            e.Property(x => x.ReferralCode).HasMaxLength(12);
            e.Property(x => x.PageTheme).HasMaxLength(20);
            e.HasIndex(x => x.ReferralCode).IsUnique().HasFilter("[ReferralCode] IS NOT NULL");
            e.HasIndex(x => x.ReferredByBusinessId);
            e.Property((x => x.Name)).IsRequired().HasMaxLength(200);
            // Optional: unique only when filled in (SQL Server filters out the empty ones)
            e.Property(x => x.OrgNumber).HasMaxLength(9);
            e.HasIndex(x => x.OrgNumber).IsUnique().HasFilter("[OrgNumber] IS NOT NULL");
            e.Property(x => x.Slug).IsRequired().HasMaxLength(80);
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.PostalCode).IsRequired().HasMaxLength(4);
            e.Property(x => x.Category).HasConversion<string>().IsRequired().HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(250);
            e.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(20);
            e.Property(x => x.City).IsRequired().HasMaxLength(200);
            e.Property(x => x.Address).IsRequired().HasMaxLength(200);
            e.Property(x => x.Website).HasMaxLength(200);
            e.Property(x => x.GoogleReviewUrl).HasMaxLength(300);
            e.Property(x => x.ReferralSource).HasMaxLength(50);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.ApprovalTokenHash).HasMaxLength(64);
            e.HasIndex(x => x.ApprovalTokenHash);
            e.Property(x => x.OwnerInviteEmail).HasMaxLength(250);
            e.Property(x => x.OwnerInviteTokenHash).HasMaxLength(64);
            e.HasIndex(x => x.OwnerInviteTokenHash);
            e.Property(x => x.PreviewToken).HasMaxLength(64);
            e.Property(x => x.CalendarFeedToken).HasMaxLength(64);
            e.HasIndex(x => x.CalendarFeedToken).IsUnique();
            e.Property(x => x.AdminNote).HasMaxLength(2000);
            e.Property(x => x.LoyaltyReward).HasMaxLength(100);
            e.Property(x => x.SuspendedReason).HasMaxLength(300);
            e.HasData(
                new Business
                {
                    Id = new Guid("11111111-1111-1111-1111-111111111111"),
                    Name = "Klipp & Stil Frisør",
                    Slug = "klipp-og-stil-frisor-oslo",
                    OrgNumber = "999000001",
                    Category = BusinessCategory.Frisor,
                    Description = "Hårklipp og farging for hele familien.",
                    Email = "post@klippogstil.example",
                    PhoneNumber = "+4722000001",
                    Address = "Karl Johans gate 10",
                    PostalCode = "0154",
                    City = "Oslo",
                    Latitude = 59.91181,
                    Longitude = 10.74646,
                    CreatedUtc = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Business
                {
                    Id = new Guid("22222222-2222-2222-2222-222222222222"),
                    Name = "Fjord Bygg AS",
                    Slug = "fjord-bygg-as-bergen",
                    OrgNumber = "999000002",
                    Category = BusinessCategory.Bygg,
                    Description = "Befaring og oppussing av bad og kjøkken.",
                    Email = "kontakt@fjordbygg.example",
                    PhoneNumber = "+4755000002",
                    Address = "Bryggen 5",
                    PostalCode = "5003",
                    City = "Bergen",
                    Latitude = 60.39612,
                    Longitude = 5.32553,
                    CreatedUtc = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Business
                {
                    Id = new Guid("33333333-3333-3333-3333-333333333333"),
                    Name = "Nordlys Massasje",
                    Slug = "nordlys-massasje-trondheim",
                    OrgNumber = "999000003",
                    Category = BusinessCategory.Massasje,
                    Description = "Klassisk massasje og hot stone i Trondheim sentrum.",
                    Email = "time@nordlysmassasje.example",
                    PhoneNumber = "+4773000003",
                    Address = "Munkegata 20",
                    PostalCode = "7011",
                    City = "Trondheim",
                    Latitude = 63.42952,
                    Longitude = 10.39516,
                    CreatedUtc = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)
                });
        });

        modelBuilder.Entity<Service>(e =>
        {
            e.Property((x => x.Name)).IsRequired().HasMaxLength(200);
            e.Property(x => x.Category).HasMaxLength(60);
            e.Property((x => x.PriceNok)).HasPrecision(10, 2);
            e.Property(x => x.PriceType).HasConversion<string>().HasMaxLength(30);
            // The search asks "does it have a service?" and "is it called klipp?" for every business
            e.HasIndex(x => x.BusinessId).IncludeProperties(x => new { x.IsDeleted, x.Name, x.DurationMinutes });
            e.HasData(
                new Service
                {
                    Id = new Guid("a1111111-0000-0000-0000-000000000001"), Name = "Dameklipp",
                    Description = "Klipp, vask og styling", DurationMinutes = 60, PriceType = PriceType.FastPris,
                    PriceNok = 790m, BusinessId = new Guid("11111111-1111-1111-1111-111111111111")
                },
                new Service
                {
                    Id = new Guid("a1111111-0000-0000-0000-000000000002"), Name = "Herreklipp", DurationMinutes = 30,
                    PriceType = PriceType.FastPris, PriceNok = 450m,
                    BusinessId = new Guid("11111111-1111-1111-1111-111111111111")
                },
                new Service
                {
                    Id = new Guid("a1111111-0000-0000-0000-000000000003"), Name = "Farging",
                    Description = "Inkludert vask og føn", DurationMinutes = 120, PriceType = PriceType.FastPris,
                    PriceNok = 1490m, BusinessId = new Guid("11111111-1111-1111-1111-111111111111")
                },
                new Service
                {
                    Id = new Guid("a2222222-0000-0000-0000-000000000001"), Name = "Befaring",
                    Description = "Gratis befaring og tilbud", DurationMinutes = 60, PriceType = PriceType.EtterAvtale,
                    PriceNok = null, BusinessId = new Guid("22222222-2222-2222-2222-222222222222")
                },
                new Service
                {
                    Id = new Guid("a2222222-0000-0000-0000-000000000002"), Name = "Fliselegging",
                    Description = "Bad og kjøkken", DurationMinutes = 60, PriceType = PriceType.PerKvadratmeter,
                    PriceNok = 950m, BusinessId = new Guid("22222222-2222-2222-2222-222222222222")
                },
                new Service
                {
                    Id = new Guid("a2222222-0000-0000-0000-000000000003"), Name = "Snekkerarbeid", DurationMinutes = 60,
                    PriceType = PriceType.PerTime, PriceNok = 850m,
                    BusinessId = new Guid("22222222-2222-2222-2222-222222222222")
                },
                new Service
                {
                    Id = new Guid("a3333333-0000-0000-0000-000000000001"), Name = "Klassisk massasje",
                    Description = "Hele kroppen, 50 minutter", DurationMinutes = 50,
                    PriceType = PriceType.FastPris, PriceNok = 890m,
                    BusinessId = new Guid("33333333-3333-3333-3333-333333333333")
                },
                new Service
                {
                    Id = new Guid("a3333333-0000-0000-0000-000000000002"), Name = "Hot stone-massasje",
                    DurationMinutes = 60, PriceType = PriceType.FastPris, PriceNok = 990m,
                    BusinessId = new Guid("33333333-3333-3333-3333-333333333333")
                });
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.LastName).IsRequired().HasMaxLength(200);
            e.Property(x => x.StaffEmail).HasMaxLength(250);
            e.Property(x => x.StaffInviteTokenHash).HasMaxLength(64);
            e.HasIndex(x => x.StaffInviteTokenHash);
            e.Property(x => x.StaffUserId).HasMaxLength(450);
            // /ansatt looks up the employees connected to the logged-in account
            e.HasIndex(x => x.StaffUserId);
            e.HasData(
                new Employee
                {
                    Id = new Guid("b1111111-0000-0000-0000-000000000001"), Name = "Ingrid", LastName = "Hansen",
                    BusinessId = new Guid("11111111-1111-1111-1111-111111111111")
                },
                new Employee
                {
                    Id = new Guid("b1111111-0000-0000-0000-000000000002"), Name = "Sofie", LastName = "Berg",
                    BusinessId = new Guid("11111111-1111-1111-1111-111111111111")
                },
                new Employee
                {
                    Id = new Guid("b2222222-0000-0000-0000-000000000001"), Name = "Lars", LastName = "Johansen",
                    BusinessId = new Guid("22222222-2222-2222-2222-222222222222")
                },
                new Employee
                {
                    Id = new Guid("b3333333-0000-0000-0000-000000000001"), Name = "Kari", LastName = "Nordmann",
                    BusinessId = new Guid("33333333-3333-3333-3333-333333333333")
                });
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.Property(x => x.ExtraServices).HasMaxLength(400);
            e.Property(x => x.Source).HasMaxLength(20);
            e.Property(x => x.VisitAddress).HasMaxLength(besti2.Application.Bookings.BookingRules.MaxVisitAddressLength);
            // One active booking per employee and start time; cancelled ones and places on a kurs do not count
            // (a course date has many participants at the same time, its seats are counted in BookingService)
            // EndUtc is stored in the index too: the free-times search then never has to open the booking rows
            e.HasIndex(x => new { x.EmployeeId, x.StartUtc })
                .IsUnique()
                .HasFilter("[Status] <> 'Avlyst' AND [CourseDateId] IS NULL")
                .IncludeProperties(x => x.EndUtc);
            e.HasIndex(x => x.CustomerUserId);
            // The business calendar reads a week per service; EndUtc in the index saves opening every row
            e.HasIndex(x => new { x.ServiceId, x.StartUtc }).IncludeProperties(x => x.EndUtc);
            // "Møtte ikke" counts in the calendar: a small index with only those visits
            e.HasIndex(x => new { x.ServiceId, x.CustomerEmail })
                .HasFilter("[Status] = 'MotteIkke'")
                .HasDatabaseName("IX_Bookings_NoShows");
            // Reminders and the pending-bookings check every 15 minutes look for a status and a time range
            e.HasIndex(x => new { x.Status, x.StartUtc });
            // The reminder job only looks at confirmed visits that still wait for a mail: a tiny index instead of reading all
            e.HasIndex(x => x.StartUtc)
                .HasFilter("[Status] = 'Bekreftet' AND [ReminderSentUtc] IS NULL AND [NoReminder] = 0")
                .HasDatabaseName("IX_Bookings_ReminderDue");
            // The daily anonymizer looks for visits that ended more than 3 years ago. Only rows that still have
            // customer data are in it: then free-time searches can never use it (with a plain EndUtc index the
            // database once kept a plan for year 2099 and later read every booking for a normal date)
            e.HasIndex(x => x.EndUtc)
                .HasFilter($"[CustomerEmail] <> N'{BookingAnonymizer.AnonymizedEmail}'")
                .HasDatabaseName("IX_Bookings_ToAnonymize");
            e.HasOne(x => x.Employee).WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Service).WithMany()
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.PriceNok).HasPrecision(10, 2);
            e.Property(x => x.CustomerEmail).IsRequired().HasMaxLength(250);
            e.Property(x => x.CustomerName).IsRequired().HasMaxLength(100);
            e.Property(x => x.CustomerPhone).IsRequired().HasMaxLength(20);
            e.Property(x => x.CustomerNote).HasMaxLength(500);
            e.Property(x => x.NewTimeTokenHash).HasMaxLength(64);
            e.HasIndex(x => x.NewTimeTokenHash);
            e.Property(x => x.AttendanceTokenHash).HasMaxLength(64);
            e.HasIndex(x => x.AttendanceTokenHash);
            e.Property(x => x.AttendanceConfirmedUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.Property(x => x.PreviousStartUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.Property(x => x.StartUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.EndUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.ReminderSentUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.Property(x => x.NoShowEmailSentUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.Property(x => x.PendingReminderSentUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.Property(x => x.SoonNoticeSentUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            // BESTI sammen: the business calendar finds the other visit of the same invitation
            e.HasIndex(x => x.InviteId).HasFilter("[InviteId] IS NOT NULL");
        });
        // BESTI-chat: goes with the invitation (also when the inviter deletes the account)
        modelBuilder.Entity<BookingMessage>(e =>
        {
            // The messages go with the visit (a business deleted with its bookings)
            e.HasOne(x => x.Booking).WithMany()
                .HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.BookingId, x.CreatedUtc });
            // The e-mail job looks for unread, not yet mailed messages
            e.HasIndex(x => x.CreatedUtc).HasFilter("[ReadUtc] IS NULL AND [EmailedUtc] IS NULL");
            e.Property(x => x.Text).IsRequired().HasMaxLength(500);
            e.Property(x => x.PhotoFileName).HasMaxLength(100);
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });

        modelBuilder.Entity<InviteMessage>(e =>
        {
            e.HasOne(x => x.Invite).WithMany()
                .HasForeignKey(x => x.InviteId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.InviteId, x.CreatedUtc });
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId).HasFilter("[UserId] IS NOT NULL");
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Text).IsRequired().HasMaxLength(500);
            e.Property(x => x.Icon).HasMaxLength(20);
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
        modelBuilder.Entity<InviteReaction>(e =>
        {
            e.HasKey(x => new { x.MessageId, x.UserId, x.Kind });
            e.HasOne(x => x.Message).WithMany(x => x.Reactions)
                .HasForeignKey(x => x.MessageId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.Property(x => x.Kind).HasMaxLength(20);
        });
        modelBuilder.Entity<BookingInvite>(e =>
        {
            e.Property(x => x.TokenHash).IsRequired().HasMaxLength(64);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.Property(x => x.InviterUserId).IsRequired().HasMaxLength(450);
            e.HasIndex(x => x.InviterUserId);
            e.Property(x => x.InviterPhone).IsRequired().HasMaxLength(20);
            e.Property(x => x.InviterNote).HasMaxLength(500);
            e.Property(x => x.PayMode).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
            // Restrict: SQL Server allows only one cascade path (Business -> Service -> BookingInvite would be a second)
            e.HasOne(x => x.Service).WithMany()
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.StartUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.ExpiresUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.AnsweredUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            e.Property(x => x.ClosedUtc)
                .HasConversion(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
            // The job every 15 minutes looks only for groups still open
            e.HasIndex(x => x.ExpiresUtc).HasFilter("[ClosedUtc] IS NULL");
        });
        modelBuilder.Entity<OpeningHours>(e =>
        {
            e.HasIndex(x => new { x.BusinessId, x.DayOfWeek }).IsUnique();
            e.HasData(
                Hours(1, KlippOgStilId, DayOfWeek.Monday, 9, 17),
                Hours(2, KlippOgStilId, DayOfWeek.Tuesday, 9, 17),
                Hours(3, KlippOgStilId, DayOfWeek.Wednesday, 9, 17),
                Hours(4, KlippOgStilId, DayOfWeek.Thursday, 9, 19),
                Hours(5, KlippOgStilId, DayOfWeek.Friday, 9, 17),
                Hours(6, KlippOgStilId, DayOfWeek.Saturday, 10, 15),
                Hours(7, FjordByggId, DayOfWeek.Monday, 7, 15),
                Hours(8, FjordByggId, DayOfWeek.Tuesday, 7, 15),
                Hours(9, FjordByggId, DayOfWeek.Wednesday, 7, 15),
                Hours(10, FjordByggId, DayOfWeek.Thursday, 7, 15),
                Hours(11, FjordByggId, DayOfWeek.Friday, 7, 15),
                Hours(12, NordlysId, DayOfWeek.Monday, 8, 16),
                Hours(13, NordlysId, DayOfWeek.Tuesday, 8, 16),
                Hours(14, NordlysId, DayOfWeek.Wednesday, 8, 16),
                Hours(15, NordlysId, DayOfWeek.Thursday, 8, 16));
        });
        modelBuilder.Entity<BusinessImage>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().IsRequired().HasMaxLength(20);
            e.Property(x => x.FileName).IsRequired().HasMaxLength(100);
            e.Property(x => x.Caption).HasMaxLength(200);
            e.HasIndex(x => new { x.BusinessId, x.Kind });
        });
        modelBuilder.Entity<Review>(e =>
        {
            e.HasIndex(x => x.BookingId).IsUnique(); // one review per booking
            // Stars in the index: the stars on the search cards are counted without opening the reviews
            e.HasIndex(x => x.BusinessId).IncludeProperties(x => x.Stars);
            e.HasOne(x => x.Booking).WithMany()
                .HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CustomerUserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.CustomerName).IsRequired().HasMaxLength(100);
            e.Property(x => x.Comment).HasMaxLength(500);
            e.Property(x => x.BusinessReply).HasMaxLength(500);
            e.Property(x => x.PhotoFileName).HasMaxLength(100);
            e.Property(x => x.HiddenReason).HasMaxLength(300);
        });
        modelBuilder.Entity<ReviewHelpful>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            // One "Nyttig" per review and person
            e.HasIndex(x => new { x.ReviewId, x.UserId }).IsUnique();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Review).WithMany()
                .HasForeignKey(x => x.ReviewId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CustomerNote>(e =>
        {
            e.Property(x => x.CustomerUserId).HasMaxLength(450);
            e.Property(x => x.CustomerPhone).HasMaxLength(20);
            e.Property(x => x.Text).IsRequired().HasMaxLength(1000);
            // One note per customer in each business
            e.HasIndex(x => new { x.BusinessId, x.CustomerUserId }).IsUnique()
                .HasFilter("[CustomerUserId] IS NOT NULL");
            e.HasIndex(x => new { x.BusinessId, x.CustomerPhone }).IsUnique()
                .HasFilter("[CustomerPhone] IS NOT NULL");
            e.HasIndex(x => x.CustomerUserId);
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.UpdatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
        modelBuilder.Entity<ImportedCustomer>(e =>
        {
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
            e.Property(x => x.Phone).IsRequired().HasMaxLength(20);
            e.Property(x => x.PhoneKey).IsRequired().HasMaxLength(15);
            e.Property(x => x.Email).HasMaxLength(250);
            // One imported customer per phone number in each business
            e.HasIndex(x => new { x.BusinessId, x.PhoneKey }).IsUnique();
            e.HasIndex(x => x.ImportedUtc);
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.ImportedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
        modelBuilder.Entity<AdminAction>(e =>
        {
            e.Property(x => x.AdminEmail).IsRequired().HasMaxLength(320);
            e.Property(x => x.Text).IsRequired().HasMaxLength(500);
            e.HasIndex(x => x.CreatedUtc);
            e.HasIndex(x => x.BusinessId);
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
        modelBuilder.Entity<Notification>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.CreatedUtc });
            e.HasIndex(x => new { x.BusinessId, x.CreatedUtc });
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.Text).IsRequired().HasMaxLength(300);
            e.Property(x => x.Link).HasMaxLength(300);
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            // The push job looks for new ones not sent yet
            e.HasIndex(x => new { x.PushedUtc, x.CreatedUtc });
        });
        modelBuilder.Entity<WebPushSubscription>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.BusinessId);
            // 800 characters: still fits in a SQL Server index (the addresses are about 200-500)
            e.Property(x => x.Endpoint).IsRequired().HasMaxLength(800);
            e.HasIndex(x => x.Endpoint).IsUnique();
            e.Property(x => x.P256dh).IsRequired().HasMaxLength(200);
            e.Property(x => x.Auth).IsRequired().HasMaxLength(100);
        });
        modelBuilder.Entity<WaitlistEntry>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            // The job looks only at the ones still waiting
            e.HasIndex(x => x.Date).HasFilter("[NotifiedUtc] IS NULL");
            e.Property(x => x.KnownFreeTimes).IsRequired().HasMaxLength(4000);
            // A deleted business takes its services and so the waiting customers with it (one cascade path)
            e.HasOne(x => x.Service).WithMany()
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RebookReminder>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            // One reminder per customer and service
            e.HasIndex(x => new { x.UserId, x.ServiceId }).IsUnique();
            e.HasOne(x => x.Service).WithMany()
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OfferCampaign>(e =>
        {
            e.Property(x => x.Title).IsRequired().HasMaxLength(80);
            e.Property(x => x.Text).IsRequired().HasMaxLength(1000);
            e.HasIndex(x => new { x.BusinessId, x.CreatedUtc });
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OfferConsent>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.Source).IsRequired().HasMaxLength(20);
            e.Property(x => x.UnsubscribeToken).IsRequired().HasMaxLength(64);
            // One yes per customer and business
            e.HasIndex(x => new { x.UserId, x.BusinessId }).IsUnique();
            e.HasIndex(x => x.UnsubscribeToken).IsUnique();
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Favorite>(e =>
        {
            e.Property(x => x.UserId).IsRequired().HasMaxLength(450);
            // One heart per customer and business
            e.HasIndex(x => new { x.UserId, x.BusinessId }).IsUnique();
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Feedback>(e =>
        {
            e.Property(x => x.FromEmail).IsRequired().HasMaxLength(256);
            e.Property(x => x.Text).IsRequired().HasMaxLength(2000);
            e.Property(x => x.Page).HasMaxLength(200);
            e.HasIndex(x => new { x.BusinessId, x.CreatedUtc });
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProposalRequest>(e =>
        {
            e.Property(x => x.BusinessName).IsRequired().HasMaxLength(200);
            e.Property(x => x.Link).HasMaxLength(300);
            e.Property(x => x.OrgNumber).HasMaxLength(9);
            e.Property(x => x.Contact).IsRequired().HasMaxLength(256);
            e.Property(x => x.Source).HasMaxLength(40);
            e.HasIndex(x => x.CreatedUtc);
        });

        modelBuilder.Entity<ContentReport>(e =>
        {
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ReporterUserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.ReporterEmail).IsRequired().HasMaxLength(256);
            e.Property(x => x.AuthorUserId).HasMaxLength(450);
            e.Property(x => x.AuthorLabel).IsRequired().HasMaxLength(300);
            e.Property(x => x.Reason).IsRequired().HasMaxLength(30);
            e.Property(x => x.Details).HasMaxLength(500);
            e.Property(x => x.ContentText).IsRequired().HasMaxLength(2000);
            e.HasIndex(x => new { x.ReporterUserId, x.CreatedUtc });
            e.HasIndex(x => new { x.Kind, x.TargetId });
            e.HasIndex(x => x.HandledUtc);
        });

        modelBuilder.Entity<BusinessSlugRedirect>(e =>
        {
            e.Property(x => x.OldSlug).IsRequired().HasMaxLength(80);
            e.HasIndex(x => x.OldSlug).IsUnique();
            e.HasOne(x => x.Business).WithMany().HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserBlock>(e =>
        {
            e.Property(x => x.BlockerUserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.BlockedUserId).IsRequired().HasMaxLength(450);
            e.HasIndex(x => new { x.BlockerUserId, x.BlockedUserId }).IsUnique();
            e.HasIndex(x => x.BlockedUserId);
        });

        modelBuilder.Entity<BookingSeries>(e =>
        {
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CourseDate>(e =>
        {
            // The booking page lists the coming dates of one service; the free-times search reads one employee's
            e.HasIndex(x => new { x.ServiceId, x.StartUtc });
            e.HasIndex(x => new { x.EmployeeId, x.StartUtc }).IncludeProperties(x => x.EndUtc);
            e.HasOne(x => x.Service).WithMany()
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Employee).WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.HasIndex(x => x.CourseDateId);
            e.HasOne(x => x.CourseDate).WithMany()
                .HasForeignKey(x => x.CourseDateId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Booking>(e =>
        {
            e.HasIndex(x => x.SeriesId);
            e.HasOne(x => x.Series).WithMany()
                .HasForeignKey(x => x.SeriesId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<FriendTip>(e =>
        {
            e.Property(x => x.ReferrerUserId).IsRequired().HasMaxLength(450);
            e.Property(x => x.FriendUserId).IsRequired().HasMaxLength(450);
            // A friend counts once per business
            e.HasIndex(x => new { x.BusinessId, x.FriendUserId }).IsUnique();
            e.HasIndex(x => x.ReferrerUserId);
            e.HasIndex(x => x.FriendBookingId);
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.FriendBooking).WithMany()
                .HasForeignKey(x => x.FriendBookingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LoyaltyRedemption>(e =>
        {
            e.Property(x => x.CustomerUserId).IsRequired().HasMaxLength(450);
            e.HasIndex(x => new { x.BusinessId, x.CustomerUserId });
            e.HasIndex(x => x.CustomerUserId);
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OutboxEmail>(e =>
        {
            e.HasIndex(x => x.NextAttemptUtc);
            e.Property(x => x.To).IsRequired().HasMaxLength(320);
            e.Property(x => x.Subject).IsRequired().HasMaxLength(400);
            e.Property(x => x.Body).IsRequired();
            // Two senders (e.g. the old and the new API during a deploy) can never take the same e-mail:
            // the second save fails because NextAttemptUtc has changed
            e.Property(x => x.NextAttemptUtc).IsConcurrencyToken()
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.CreatedUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
        modelBuilder.Entity<TimeOff>(e =>
        {
            e.HasIndex(x => new { x.BusinessId, x.StartUtc });
            e.HasOne(x => x.Business).WithMany()
                .HasForeignKey(x => x.BusinessId)
                .OnDelete(DeleteBehavior.Cascade);
            // Restrict: SQL Server allows only one cascade path (Business -> Employee -> TimeOff would be a second)
            e.HasOne(x => x.Employee).WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Reason).HasMaxLength(100);
            e.Property(x => x.StartUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.EndUtc)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
    }

    // Seed helpers for OpeningHours
    private static readonly Guid KlippOgStilId = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid FjordByggId = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid NordlysId = new("33333333-3333-3333-3333-333333333333");

    private static OpeningHours Hours(int number, Guid businessId, DayOfWeek day, int opensHour, int closesHour) =>
        new()
        {
            Id = new Guid($"c0000000-0000-0000-0000-{number:D12}"),
            BusinessId = businessId,
            DayOfWeek = day,
            OpensAt = new TimeOnly(opensHour, 0),
            ClosesAt = new TimeOnly(closesHour, 0)
        };
}