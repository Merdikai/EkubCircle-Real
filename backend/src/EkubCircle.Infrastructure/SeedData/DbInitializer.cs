using Microsoft.EntityFrameworkCore;
using EkubCircle.Domain.Entities;
using EkubCircle.Domain.Enums;
using EkubCircle.Infrastructure.Persistence.Context;

namespace EkubCircle.Infrastructure.SeedData;

public static class DbInitializer
{
    public static async Task SeedAsync(EkubDbContext context, bool seedDemoData = true)
    {
        if (!context.Database.IsRelational())
        {
            await context.Database.EnsureCreatedAsync();
        }
        else if (context.Database.IsNpgsql())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.MigrateAsync();
            await EnsureSqliteUpgradeSchemaAsync(context);
        }

        if (!seedDemoData)
        {
            return;
        }

        if (await context.Users.AnyAsync())
        {
            await EnsureEnhancementSeedAsync(context);
            return; // DB has been seeded already
        }

        // 1. Seed Users
        string adminPasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!");
        string userPasswordHash = BCrypt.Net.BCrypt.HashPassword("Ekub123!");

        var admin = new User
        {
            FullName = "Platform Administrator",
            Email = "admin@ekubcircle.local",
            Phone = "+251911000000",
            PasswordHash = adminPasswordHash,
            Role = UserRole.Admin,
            WalletBalance = 99999m,
            Bio = "Platform administrator overseeing EkubCircle ledger integrity.",
            AvatarUrl = null,
            CreatedAt = DateTime.UtcNow.AddDays(-30)
        };

        var organizer = new User
        {
            FullName = "Abebe Bikila",
            Email = "organizer@ekub.local",
            Phone = "+251911111111",
            PasswordHash = userPasswordHash,
            Role = UserRole.Organizer,
            WalletBalance = 12500m,
            Bio = "Community Ekub organizer based in Bole, Addis Ababa.",
            AvatarUrl = null,
            CreatedAt = DateTime.UtcNow.AddDays(-20)
        };

        var member1 = new User
        {
            FullName = "Hana Girma",
            Email = "member1@ekub.local",
            Phone = "+251911222222",
            PasswordHash = userPasswordHash,
            Role = UserRole.Member,
            WalletBalance = 4500m,
            Bio = "Software engineer & consistent weekly saver.",
            AvatarUrl = null,
            CreatedAt = DateTime.UtcNow.AddDays(-19)
        };

        var member2 = new User
        {
            FullName = "Dawit Tadesse",
            Email = "member2@ekub.local",
            Phone = "+251911333333",
            PasswordHash = userPasswordHash,
            Role = UserRole.Member,
            WalletBalance = 5000m,
            Bio = "Coffee roaster & small business founder.",
            AvatarUrl = null,
            CreatedAt = DateTime.UtcNow.AddDays(-18)
        };

        var member3 = new User
        {
            FullName = "Meron Bekele",
            Email = "member3@ekub.local",
            Phone = "+251911444444",
            PasswordHash = userPasswordHash,
            Role = UserRole.Member,
            WalletBalance = 6000m,
            Bio = "Product designer passionate about community finance.",
            AvatarUrl = null,
            CreatedAt = DateTime.UtcNow.AddDays(-17)
        };

        var member4 = new User
        {
            FullName = "Selam Fikre",
            Email = "member4@ekub.local",
            Phone = "+251911555555",
            PasswordHash = userPasswordHash,
            Role = UserRole.Member,
            WalletBalance = 3500m,
            Bio = "Architect & long-term Ekub participant.",
            AvatarUrl = null,
            CreatedAt = DateTime.UtcNow.AddDays(-16)
        };

        context.Users.AddRange(admin, organizer, member1, member2, member3, member4);
        await context.SaveChangesAsync();

        // 2. Seed Active Circle: "Bole Tech Savings Circle"
        var activeCircle = new Circle
        {
            Name = "Bole Tech Savings Circle",
            Description = "Weekly rotating savings circle for Addis tech builders, designers, and engineers.",
            Category = CircleCategory.Tech,
            IsPublic = true,
            InviteCode = "EK-BOLE-2026",
            ContributionAmount = 1000m,
            GracePeriodHours = 24,
            LateFeePercent = 2m,
            OrganizerFeePercent = 0m,
            Frequency = CircleFrequency.Weekly,
            MaxMembers = 5,
            Status = CircleStatus.Active,
            CreatedByUserId = organizer.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-14),
            StartDate = DateTime.UtcNow.AddDays(-14)
        };

        // Seed Forming / Draft Circle: "Arat Kilo Traders Ekub"
        var formingCircle = new Circle
        {
            Name = "Arat Kilo Traders Ekub",
            Description = "Monthly capital-building Ekub for local merchants and shop owners around Arat Kilo.",
            Category = CircleCategory.Business,
            IsPublic = true,
            InviteCode = "EK-ARAT-2026",
            ContributionAmount = 2500m,
            GracePeriodHours = 48,
            LateFeePercent = 2.5m,
            OrganizerFeePercent = 1m,
            Frequency = CircleFrequency.Monthly,
            MaxMembers = 10,
            Status = CircleStatus.Forming,
            CreatedByUserId = organizer.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        };

        context.Circles.AddRange(activeCircle, formingCircle);
        await context.SaveChangesAsync();

        // 3. Seed Circle Members for Active Circle
        var cmOrganizer = new CircleMember
        {
            CircleId = activeCircle.Id,
            UserId = organizer.Id,
            MemberOrder = 1,
            RoleInCircle = CircleRole.Organizer,
            HasReceived = true, // Received round 1 pot
            JoinedAt = DateTime.UtcNow.AddDays(-14)
        };

        var cmHana = new CircleMember
        {
            CircleId = activeCircle.Id,
            UserId = member1.Id,
            MemberOrder = 2,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow.AddDays(-14)
        };

        var cmDawit = new CircleMember
        {
            CircleId = activeCircle.Id,
            UserId = member2.Id,
            MemberOrder = 3,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow.AddDays(-14)
        };

        var cmMeron = new CircleMember
        {
            CircleId = activeCircle.Id,
            UserId = member3.Id,
            MemberOrder = 4,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow.AddDays(-14)
        };

        var cmSelam = new CircleMember
        {
            CircleId = activeCircle.Id,
            UserId = member4.Id,
            MemberOrder = 5,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow.AddDays(-14)
        };

        // Members for Forming Circle (sequential order 1..N)
        var cmForming1 = new CircleMember
        {
            CircleId = formingCircle.Id,
            UserId = organizer.Id,
            MemberOrder = 1,
            RoleInCircle = CircleRole.Organizer,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow.AddDays(-2)
        };

        var cmForming2 = new CircleMember
        {
            CircleId = formingCircle.Id,
            UserId = member1.Id,
            MemberOrder = 2,
            RoleInCircle = CircleRole.Member,
            HasReceived = false,
            JoinedAt = DateTime.UtcNow.AddDays(-1)
        };

        context.CircleMembers.AddRange(cmOrganizer, cmHana, cmDawit, cmMeron, cmSelam, cmForming1, cmForming2);
        await context.SaveChangesAsync();

        // 4. Seed Rounds for Active Circle (5 members -> 5 rounds)
        var round1 = new Round
        {
            CircleId = activeCircle.Id,
            RoundNumber = 1,
            WinnerMemberId = cmOrganizer.Id,
            Status = RoundStatus.PaidOut,
            PotAmount = 5000m,
            DueDate = DateTime.UtcNow.AddDays(-7),
            DrawnAt = DateTime.UtcNow.AddDays(-7)
        };

        var round2 = new Round
        {
            CircleId = activeCircle.Id,
            RoundNumber = 2,
            WinnerMemberId = cmHana.Id,
            Status = RoundStatus.Open,
            PotAmount = 3000m,
            DueDate = DateTime.UtcNow.AddDays(7),
            DrawnAt = null
        };

        var round3 = new Round
        {
            CircleId = activeCircle.Id,
            RoundNumber = 3,
            WinnerMemberId = cmDawit.Id,
            Status = RoundStatus.Pending,
            PotAmount = 0m,
            DueDate = DateTime.UtcNow.AddDays(14)
        };

        var round4 = new Round
        {
            CircleId = activeCircle.Id,
            RoundNumber = 4,
            WinnerMemberId = cmMeron.Id,
            Status = RoundStatus.Pending,
            PotAmount = 0m,
            DueDate = DateTime.UtcNow.AddDays(21)
        };

        var round5 = new Round
        {
            CircleId = activeCircle.Id,
            RoundNumber = 5,
            WinnerMemberId = cmSelam.Id,
            Status = RoundStatus.Pending,
            PotAmount = 0m,
            DueDate = DateTime.UtcNow.AddDays(28)
        };

        context.Rounds.AddRange(round1, round2, round3, round4, round5);
        await context.SaveChangesAsync();

        // 5. Seed Payments for Round 1 (All 5 paid -> 5000 Birr pot disbursed)
        var p1_1 = new Payment { RoundId = round1.Id, CircleMemberId = cmOrganizer.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Telebirr", TransactionReference = "TLB-BT-R1-001", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-8), RecordedByUserId = organizer.Id };
        var p1_2 = new Payment { RoundId = round1.Id, CircleMemberId = cmHana.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Chapa", TransactionReference = "CHP-BT-R1-002", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-8), RecordedByUserId = organizer.Id };
        var p1_3 = new Payment { RoundId = round1.Id, CircleMemberId = cmDawit.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "CBEBirr", TransactionReference = "CBE-BT-R1-003", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-7), RecordedByUserId = organizer.Id };
        var p1_4 = new Payment { RoundId = round1.Id, CircleMemberId = cmMeron.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Cash", TransactionReference = "CSH-BT-R1-004", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-7), RecordedByUserId = organizer.Id };
        var p1_5 = new Payment { RoundId = round1.Id, CircleMemberId = cmSelam.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Telebirr", TransactionReference = "TLB-BT-R1-005", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-7), RecordedByUserId = organizer.Id };

        // Seed Payments for Round 2 (3 paid: Abebe, Hana, Dawit; Meron and Selam pending)
        var p2_1 = new Payment { RoundId = round2.Id, CircleMemberId = cmOrganizer.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Telebirr", TransactionReference = "TLB-BT-R2-001", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-1), RecordedByUserId = organizer.Id };
        var p2_2 = new Payment { RoundId = round2.Id, CircleMemberId = cmHana.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Chapa", TransactionReference = "CHP-BT-R2-002", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddDays(-1), RecordedByUserId = organizer.Id };
        var p2_3 = new Payment { RoundId = round2.Id, CircleMemberId = cmDawit.Id, Amount = 1000m, PaymentType = PaymentType.Normal, PaymentMethod = "Wallet", TransactionReference = "WLT-BT-R2-003", Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow.AddHours(-3), RecordedByUserId = organizer.Id };

        context.Payments.AddRange(p1_1, p1_2, p1_3, p1_4, p1_5, p2_1, p2_2, p2_3);

        // 6. Seed Join Requests (e.g. member3 requests to join forming circle)
        var joinRequest = new JoinRequest
        {
            CircleId = formingCircle.Id,
            RequestedUserId = member3.Id,
            RequestedByUserId = member3.Id,
            Status = JoinRequestStatus.Pending,
            Message = "Hello! I'd like to join the Arat Kilo Traders Ekub.",
            CreatedAt = DateTime.UtcNow.AddHours(-5)
        };

        context.JoinRequests.Add(joinRequest);

        // 7. Seed Notifications (e.g. notification to organizer about join request, and to member2 about payment)
        var notif1 = new Notification
        {
            UserId = organizer.Id,
            Type = "JoinRequest",
            Title = "New Join Request",
            Message = $"{member3.FullName} has requested to join '{formingCircle.Name}'.",
            RelatedEntityId = formingCircle.Id,
            IsRead = false,
            CreatedAt = DateTime.UtcNow.AddHours(-5)
        };

        var notif2 = new Notification
        {
            UserId = member2.Id,
            Type = "PaymentReceived",
            Title = "Payment Confirmed",
            Message = $"Your payment of 1,000 ETB for Round 2 in '{activeCircle.Name}' has been confirmed.",
            RelatedEntityId = activeCircle.Id,
            IsRead = true,
            CreatedAt = DateTime.UtcNow.AddHours(-3),
            ReadAt = DateTime.UtcNow.AddHours(-2)
        };

        context.Notifications.AddRange(notif1, notif2);

        await context.SaveChangesAsync();

        await EnsureEnhancementSeedAsync(context);
    }

    private static async Task EnsureSqliteUpgradeSchemaAsync(EkubDbContext context)
    {
        var statements = new[]
        {
            "CREATE TABLE IF NOT EXISTS \"WalletTransactions\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_WalletTransactions\" PRIMARY KEY AUTOINCREMENT, \"UserId\" INTEGER NOT NULL, \"TransactionType\" TEXT NOT NULL, \"Amount\" TEXT NOT NULL, \"BalanceAfter\" TEXT NOT NULL, \"Channel\" TEXT NOT NULL, \"Category\" TEXT NOT NULL, \"Title\" TEXT NOT NULL, \"ReferenceCode\" TEXT NOT NULL, \"Notes\" TEXT NULL, \"RelatedCircleId\" INTEGER NULL, \"CreatedAt\" TEXT NOT NULL, CONSTRAINT \"FK_WalletTransactions_Users_UserId\" FOREIGN KEY (\"UserId\") REFERENCES \"Users\" (\"Id\") ON DELETE CASCADE);",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_WalletTransactions_ReferenceCode\" ON \"WalletTransactions\" (\"ReferenceCode\");",
            "CREATE INDEX IF NOT EXISTS \"IX_WalletTransactions_UserId_CreatedAt\" ON \"WalletTransactions\" (\"UserId\", \"CreatedAt\");",
            "CREATE TABLE IF NOT EXISTS \"AuditLogs\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_AuditLogs\" PRIMARY KEY AUTOINCREMENT, \"CircleId\" INTEGER NULL, \"ActorUserId\" INTEGER NULL, \"ActorName\" TEXT NOT NULL, \"Action\" TEXT NOT NULL, \"EntityType\" TEXT NOT NULL, \"EntityId\" INTEGER NULL, \"Summary\" TEXT NOT NULL, \"Severity\" TEXT NOT NULL, \"CreatedAt\" TEXT NOT NULL, CONSTRAINT \"FK_AuditLogs_Circles_CircleId\" FOREIGN KEY (\"CircleId\") REFERENCES \"Circles\" (\"Id\") ON DELETE SET NULL, CONSTRAINT \"FK_AuditLogs_Users_ActorUserId\" FOREIGN KEY (\"ActorUserId\") REFERENCES \"Users\" (\"Id\") ON DELETE SET NULL);",
            "CREATE INDEX IF NOT EXISTS \"IX_AuditLogs_CircleId_CreatedAt\" ON \"AuditLogs\" (\"CircleId\", \"CreatedAt\");",
            "CREATE TABLE IF NOT EXISTS \"CircleMessages\" (\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_CircleMessages\" PRIMARY KEY AUTOINCREMENT, \"CircleId\" INTEGER NOT NULL, \"AuthorUserId\" INTEGER NOT NULL, \"Content\" TEXT NOT NULL, \"IsAnnouncement\" INTEGER NOT NULL DEFAULT 0, \"IsPinned\" INTEGER NOT NULL DEFAULT 0, \"CreatedAt\" TEXT NOT NULL, CONSTRAINT \"FK_CircleMessages_Circles_CircleId\" FOREIGN KEY (\"CircleId\") REFERENCES \"Circles\" (\"Id\") ON DELETE CASCADE, CONSTRAINT \"FK_CircleMessages_Users_AuthorUserId\" FOREIGN KEY (\"AuthorUserId\") REFERENCES \"Users\" (\"Id\") ON DELETE RESTRICT);",
            "CREATE INDEX IF NOT EXISTS \"IX_CircleMessages_CircleId_CreatedAt\" ON \"CircleMessages\" (\"CircleId\", \"CreatedAt\");"
        };

        foreach (var sql in statements)
        {
            await context.Database.ExecuteSqlRawAsync(sql);
        }

        // Safely add missing columns on existing SQLite databases
        var alterStatements = new[]
        {
            "ALTER TABLE \"Users\" ADD COLUMN \"WalletBalance\" TEXT NOT NULL DEFAULT '0';",
            "ALTER TABLE \"Users\" ADD COLUMN \"PreferredLanguage\" TEXT NOT NULL DEFAULT 'en';",
            "ALTER TABLE \"Users\" ADD COLUMN \"AvatarUrl\" TEXT NULL;",
            "ALTER TABLE \"Users\" ADD COLUMN \"Bio\" TEXT NULL;",
            "ALTER TABLE \"Users\" ADD COLUMN \"LastLoginAt\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"Description\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"Category\" TEXT NOT NULL DEFAULT 'Community';",
            "ALTER TABLE \"Circles\" ADD COLUMN \"IsPublic\" INTEGER NOT NULL DEFAULT 1;",
            "ALTER TABLE \"Payments\" ADD COLUMN \"TransactionReference\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"InviteCode\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"GracePeriodHours\" INTEGER NOT NULL DEFAULT 24;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"LateFeePercent\" TEXT NOT NULL DEFAULT '0';",
            "ALTER TABLE \"Circles\" ADD COLUMN \"OrganizerFeePercent\" TEXT NOT NULL DEFAULT '0';",
            "ALTER TABLE \"Circles\" ADD COLUMN \"PausedAt\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"CancelledAt\" TEXT NULL;",
            "ALTER TABLE \"Users\" ADD COLUMN \"ConcurrencyVersion\" INTEGER NOT NULL DEFAULT 0;",
            "ALTER TABLE \"Users\" ADD COLUMN \"LatePaymentCount\" INTEGER NOT NULL DEFAULT 0;",
            "ALTER TABLE \"Users\" ADD COLUMN \"CompletedCirclesCount\" INTEGER NOT NULL DEFAULT 0;",
            "ALTER TABLE \"Rounds\" ADD COLUMN \"FeeAmount\" TEXT NOT NULL DEFAULT '0';",
            "ALTER TABLE \"Rounds\" ADD COLUMN \"NetPayoutAmount\" TEXT NOT NULL DEFAULT '0';",
            "ALTER TABLE \"Rounds\" ADD COLUMN \"ConcurrencyVersion\" INTEGER NOT NULL DEFAULT 0;",
            "ALTER TABLE \"Payments\" ADD COLUMN \"PenaltyAmount\" TEXT NOT NULL DEFAULT '0';",
            "ALTER TABLE \"Payments\" ADD COLUMN \"ReceiptUrl\" TEXT NULL;",
            "ALTER TABLE \"Payments\" ADD COLUMN \"RejectionReason\" TEXT NULL;",
            "ALTER TABLE \"Payments\" ADD COLUMN \"VerifiedByUserId\" INTEGER NULL;",
            "ALTER TABLE \"Payments\" ADD COLUMN \"VerifiedAt\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"MeetingLocation\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"Rules\" TEXT NULL;",
            "ALTER TABLE \"Circles\" ADD COLUMN \"MinMembers\" INTEGER NOT NULL DEFAULT 2;",
            "ALTER TABLE \"CircleMembers\" ADD COLUMN \"GuarantorName\" TEXT NULL;",
            "ALTER TABLE \"CircleMembers\" ADD COLUMN \"GuarantorPhone\" TEXT NULL;",
            "ALTER TABLE \"JoinRequests\" ADD COLUMN \"GuarantorName\" TEXT NULL;",
            "ALTER TABLE \"JoinRequests\" ADD COLUMN \"GuarantorPhone\" TEXT NULL;",
            "ALTER TABLE \"CircleMessages\" ADD COLUMN \"PinnedAt\" TEXT NULL;",
            "ALTER TABLE \"CircleMessages\" ADD COLUMN \"UpdatedAt\" TEXT NULL;",
            "ALTER TABLE \"Rounds\" ADD COLUMN \"WinnerConfirmedAt\" TEXT NULL;",
            "ALTER TABLE \"Rounds\" ADD COLUMN \"DisbursementReference\" TEXT NULL;",
            "ALTER TABLE \"WalletTransactions\" ADD COLUMN \"DestinationAccount\" TEXT NULL;"
        };

        foreach (var alter in alterStatements)
        {
            try
            {
                await context.Database.ExecuteSqlRawAsync(alter);
            }
            catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase))
            {
                // Column already exists
            }
        }
    }

    private static async Task EnsureEnhancementSeedAsync(EkubDbContext context)
    {
        // Upgrade legacy hackathon admin identity if an older local DB is reused
        var legacyAdmin = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@hackathon.local");
        if (legacyAdmin != null && !await context.Users.AnyAsync(u => u.Email == "admin@ekubcircle.local"))
        {
            legacyAdmin.Email = "admin@ekubcircle.local";
            if (legacyAdmin.FullName == "Hackathon Admin")
            {
                legacyAdmin.FullName = "Platform Administrator";
            }
        }

        // Remove legacy seeded Unsplash stock avatars so real initials render cleanly
        var legacyAvatarUsers = await context.Users
            .Where(u => u.AvatarUrl != null && u.AvatarUrl.Contains("images.unsplash.com"))
            .ToListAsync();
        foreach (var u in legacyAvatarUsers)
        {
            u.AvatarUrl = null;
        }

        var organizer = await context.Users.FirstOrDefaultAsync(u => u.Email == "organizer@ekub.local");
        var member1 = await context.Users.FirstOrDefaultAsync(u => u.Email == "member1@ekub.local");
        var member2 = await context.Users.FirstOrDefaultAsync(u => u.Email == "member2@ekub.local");
        var member3 = await context.Users.FirstOrDefaultAsync(u => u.Email == "member3@ekub.local");
        if (organizer == null || member1 == null || member2 == null || member3 == null)
        {
            if (legacyAdmin != null || legacyAvatarUsers.Count > 0)
            {
                await context.SaveChangesAsync();
            }
            return;
        }

        // Do not overwrite spent user wallet balances back to defaults on restart.

        // Ensure existing seeded circles have invite codes
        var circlesWithoutCodes = await context.Circles
            .Where(c => c.InviteCode == null || c.InviteCode == "")
            .ToListAsync();
        foreach (var c in circlesWithoutCodes)
        {
            c.InviteCode = c.Name switch
            {
                "Bole Tech Savings Circle" => "EK-BOLE-2026",
                "Arat Kilo Traders Ekub" => "EK-ARAT-2026",
                "Piassa Coffee Guild Ekub" => "EK-PIAS-2026",
                "CMC Diaspora Unity Ekub" => "EK-CMCD-2026",
                _ => Circle.GenerateInviteCode()
            };
        }

        // Seed additional Completed and Public Discovery Circles if absent
        if (!await context.Circles.AnyAsync(c => c.Name == "Piassa Coffee Guild Ekub"))
        {
            var completedCircle = new Circle
            {
                Name = "Piassa Coffee Guild Ekub",
                Description = "Historic Piassa coffee roasters & cafe owners savings rotation — successfully completed all 3 rounds!",
                Category = CircleCategory.Business,
                IsPublic = true,
                InviteCode = "EK-PIAS-2026",
                ContributionAmount = 2000m,
                GracePeriodHours = 24,
                LateFeePercent = 0m,
                OrganizerFeePercent = 0m,
                Frequency = CircleFrequency.Monthly,
                MaxMembers = 3,
                Status = CircleStatus.Completed,
                CreatedByUserId = organizer.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-95),
                StartDate = DateTime.UtcNow.AddDays(-90),
                CompletedAt = DateTime.UtcNow.AddDays(-5)
            };

            var discoveryCircle = new Circle
            {
                Name = "CMC Diaspora Unity Ekub",
                Description = "Open savings circle welcoming diaspora and local families building toward home & education goals.",
                Category = CircleCategory.Diaspora,
                IsPublic = true,
                InviteCode = "EK-CMCD-2026",
                ContributionAmount = 5000m,
                GracePeriodHours = 48,
                LateFeePercent = 1.5m,
                OrganizerFeePercent = 1m,
                Frequency = CircleFrequency.Monthly,
                MaxMembers = 8,
                Status = CircleStatus.Forming,
                CreatedByUserId = member1.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-4)
            };

            context.Circles.AddRange(completedCircle, discoveryCircle);
            await context.SaveChangesAsync();

            var cm1 = new CircleMember { CircleId = completedCircle.Id, UserId = organizer.Id, MemberOrder = 1, RoleInCircle = CircleRole.Organizer, HasReceived = true, JoinedAt = DateTime.UtcNow.AddDays(-90) };
            var cm2 = new CircleMember { CircleId = completedCircle.Id, UserId = member1.Id, MemberOrder = 2, RoleInCircle = CircleRole.Member, HasReceived = true, JoinedAt = DateTime.UtcNow.AddDays(-90) };
            var cm3 = new CircleMember { CircleId = completedCircle.Id, UserId = member2.Id, MemberOrder = 3, RoleInCircle = CircleRole.Member, HasReceived = true, JoinedAt = DateTime.UtcNow.AddDays(-90) };

            var dm1 = new CircleMember { CircleId = discoveryCircle.Id, UserId = member1.Id, MemberOrder = 1, RoleInCircle = CircleRole.Organizer, HasReceived = false, JoinedAt = DateTime.UtcNow.AddDays(-4) };
            var dm2 = new CircleMember { CircleId = discoveryCircle.Id, UserId = member2.Id, MemberOrder = 2, RoleInCircle = CircleRole.Member, HasReceived = false, JoinedAt = DateTime.UtcNow.AddDays(-3) };

            context.CircleMembers.AddRange(cm1, cm2, cm3, dm1, dm2);
            await context.SaveChangesAsync();

            var cr1 = new Round { CircleId = completedCircle.Id, RoundNumber = 1, WinnerMemberId = cm1.Id, Status = RoundStatus.PaidOut, PotAmount = 6000m, NetPayoutAmount = 6000m, DueDate = DateTime.UtcNow.AddDays(-60), DrawnAt = DateTime.UtcNow.AddDays(-60) };
            var cr2 = new Round { CircleId = completedCircle.Id, RoundNumber = 2, WinnerMemberId = cm2.Id, Status = RoundStatus.PaidOut, PotAmount = 6000m, NetPayoutAmount = 6000m, DueDate = DateTime.UtcNow.AddDays(-30), DrawnAt = DateTime.UtcNow.AddDays(-30) };
            var cr3 = new Round { CircleId = completedCircle.Id, RoundNumber = 3, WinnerMemberId = cm3.Id, Status = RoundStatus.PaidOut, PotAmount = 6000m, NetPayoutAmount = 6000m, DueDate = DateTime.UtcNow.AddDays(-5), DrawnAt = DateTime.UtcNow.AddDays(-5) };
            context.Rounds.AddRange(cr1, cr2, cr3);
            await context.SaveChangesAsync();

            foreach (var r in new[] { cr1, cr2, cr3 })
            {
                context.Payments.AddRange(
                    new Payment { RoundId = r.Id, CircleMemberId = cm1.Id, Amount = 2000m, PaymentType = PaymentType.Normal, PaymentMethod = "Telebirr", TransactionReference = $"TLB-PCG-R{r.RoundNumber}-1", Status = PaymentStatus.Paid, PaidAt = r.DueDate!.Value.AddDays(-1), RecordedByUserId = organizer.Id },
                    new Payment { RoundId = r.Id, CircleMemberId = cm2.Id, Amount = 2000m, PaymentType = PaymentType.Normal, PaymentMethod = "Chapa", TransactionReference = $"CHP-PCG-R{r.RoundNumber}-2", Status = PaymentStatus.Paid, PaidAt = r.DueDate!.Value.AddDays(-1), RecordedByUserId = organizer.Id },
                    new Payment { RoundId = r.Id, CircleMemberId = cm3.Id, Amount = 2000m, PaymentType = PaymentType.Normal, PaymentMethod = "CBEBirr", TransactionReference = $"CBE-PCG-R{r.RoundNumber}-3", Status = PaymentStatus.Paid, IsLate = r.RoundNumber == 2, PaidAt = r.DueDate!.Value, RecordedByUserId = organizer.Id }
                );
            }
            await context.SaveChangesAsync();
        }

        // Seed Wallet Transactions if empty
        if (!await context.WalletTransactions.AnyAsync())
        {
            context.WalletTransactions.AddRange(
                new WalletTransaction { UserId = organizer.Id, TransactionType = WalletTransactionType.Deposit, Amount = 10000m, BalanceAfter = 10000m, Channel = "CBEBirr", Category = "Top-Up", Title = "Initial Wallet Deposit", ReferenceCode = "WLT-SEED-0001", CreatedAt = DateTime.UtcNow.AddDays(-15) },
                new WalletTransaction { UserId = organizer.Id, TransactionType = WalletTransactionType.Payout, Amount = 5000m, BalanceAfter = 15000m, Channel = "BankTransfer", Category = "Bole Tech Savings Circle", Title = "Round #1 Pot Payout Received", ReferenceCode = "WLT-SEED-0002", CreatedAt = DateTime.UtcNow.AddDays(-7) },
                new WalletTransaction { UserId = organizer.Id, TransactionType = WalletTransactionType.Contribution, Amount = -1000m, BalanceAfter = 14000m, Channel = "Telebirr", Category = "Bole Tech Savings Circle", Title = "Round #2 Contribution", ReferenceCode = "WLT-SEED-0003", CreatedAt = DateTime.UtcNow.AddDays(-1) },
                new WalletTransaction { UserId = organizer.Id, TransactionType = WalletTransactionType.Withdrawal, Amount = -1500m, BalanceAfter = 12500m, Channel = "Telebirr", Category = "Cashout", Title = "Telebirr Cashout", ReferenceCode = "WLT-SEED-0004", CreatedAt = DateTime.UtcNow.AddHours(-12) },
                new WalletTransaction { UserId = member1.Id, TransactionType = WalletTransactionType.Deposit, Amount = 5500m, BalanceAfter = 5500m, Channel = "Chapa", Category = "Top-Up", Title = "Chapa Instant Top-Up", ReferenceCode = "WLT-SEED-0005", CreatedAt = DateTime.UtcNow.AddDays(-10) },
                new WalletTransaction { UserId = member1.Id, TransactionType = WalletTransactionType.Contribution, Amount = -1000m, BalanceAfter = 4500m, Channel = "Chapa", Category = "Bole Tech Savings Circle", Title = "Round #2 Contribution", ReferenceCode = "WLT-SEED-0006", CreatedAt = DateTime.UtcNow.AddDays(-1) }
            );
        }

        // Seed Audit Logs if empty
        if (!await context.AuditLogs.AnyAsync())
        {
            var boleCircle = await context.Circles.FirstOrDefaultAsync(c => c.Name == "Bole Tech Savings Circle");
            if (boleCircle != null)
            {
                var round1Id = await context.Rounds.Where(r => r.CircleId == boleCircle.Id && r.RoundNumber == 1).Select(r => (int?)r.Id).FirstOrDefaultAsync();
                context.AuditLogs.AddRange(
                    new AuditLog { CircleId = boleCircle.Id, ActorUserId = organizer.Id, ActorName = organizer.FullName, Action = "CIRCLE_STARTED", EntityType = "Circle", EntityId = boleCircle.Id, Summary = "Locked roster of 5 members and generated 5 deterministic payout rounds.", Severity = AuditSeverity.Success, CreatedAt = DateTime.UtcNow.AddDays(-14) },
                    new AuditLog { CircleId = boleCircle.Id, ActorUserId = organizer.Id, ActorName = organizer.FullName, Action = "PAYOUT_EXECUTED", EntityType = "Round", EntityId = round1Id, Summary = "Disbursed Round #1 pot of 5,000.00 ETB to Abebe Bikila.", Severity = AuditSeverity.Success, CreatedAt = DateTime.UtcNow.AddDays(-7) },
                    new AuditLog { CircleId = boleCircle.Id, ActorUserId = organizer.Id, ActorName = organizer.FullName, Action = "PAYMENT_RECORDED", EntityType = "Payment", EntityId = null, Summary = "Recorded 1,000.00 ETB contribution for Round #2 via Telebirr.", Severity = AuditSeverity.Info, CreatedAt = DateTime.UtcNow.AddDays(-1) },
                    new AuditLog { CircleId = boleCircle.Id, ActorUserId = organizer.Id, ActorName = organizer.FullName, Action = "PAYMENT_RECORDED", EntityType = "Payment", EntityId = null, Summary = "Recorded 1,000.00 ETB contribution from Dawit Tadesse for Round #2.", Severity = AuditSeverity.Info, CreatedAt = DateTime.UtcNow.AddHours(-3) }
                );
            }
        }

        // Seed Circle Messages if empty
        if (!await context.CircleMessages.AnyAsync())
        {
            var boleCircle = await context.Circles.FirstOrDefaultAsync(c => c.Name == "Bole Tech Savings Circle");
            if (boleCircle != null)
            {
                context.CircleMessages.AddRange(
                    new CircleMessage { CircleId = boleCircle.Id, AuthorUserId = organizer.Id, Content = "Welcome to Round #2! Please complete your 1,000 ETB contribution before Sunday so Hana can receive her payout on time. እንኳን ደህና መጡ!", IsAnnouncement = true, IsPinned = true, PinnedAt = DateTime.UtcNow.AddDays(-2), CreatedAt = DateTime.UtcNow.AddDays(-2) },
                    new CircleMessage { CircleId = boleCircle.Id, AuthorUserId = member1.Id, Content = "Paid my contribution via Telebirr! Excited for this week's circle.", CreatedAt = DateTime.UtcNow.AddDays(-1) },
                    new CircleMessage { CircleId = boleCircle.Id, AuthorUserId = member2.Id, Content = "Just sent mine too. Thank you everyone for staying consistent!", CreatedAt = DateTime.UtcNow.AddHours(-3) }
                );
            }
        }

        await context.SaveChangesAsync();
    }
}
