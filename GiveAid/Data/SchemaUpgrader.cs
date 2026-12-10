using GiveAid.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Data;

// EnsureCreated() only builds a brand-new database; it never alters tables in one
// that already exists. This keeps databases created by earlier versions of the
// app compatible with the current NGO application model without losing requests.
public static class SchemaUpgrader
{
    private const string Table = "[dbo].[NgoApplications]";

    public static void EnsureNgoApplications(AppDbContext db)
    {
        CreateTableIfMissing(db);

        var columns = ReadColumns(db);

        // Add the columns introduced after the first release as nullable first so
        // tables that already contain rows can be upgraded in place.
        AddColumn(db, columns, "RegistrationNumber", "NVARCHAR(100) NULL");
        AddColumn(db, columns, "Email", "NVARCHAR(150) NULL");
        AddColumn(db, columns, "Description", "NVARCHAR(1000) NULL");
        AddColumn(db, columns, "ReviewedBy", "NVARCHAR(100) NULL");
        AddColumn(db, columns, "RejectionReason", "NVARCHAR(500) NULL");
        AddColumn(db, columns, "ApprovedNgoId", "INT NULL");

        // Earlier releases used different names for three of these fields.
        CopyLegacyColumn(db, columns, "ContactEmail", "Email");
        CopyLegacyColumn(db, columns, "Mission", "Description");
        CopyLegacyColumn(db, columns, "ReviewNote", "RejectionReason");

        // Required columns cannot contain NULL when their constraints are restored.
        db.Database.ExecuteSqlRaw($"UPDATE {Table} SET [Email] = '' WHERE [Email] IS NULL");
        db.Database.ExecuteSqlRaw($"UPDATE {Table} SET [Description] = '' WHERE [Description] IS NULL");
        db.Database.ExecuteSqlRaw($"ALTER TABLE {Table} ALTER COLUMN [Email] NVARCHAR(150) NOT NULL");
        db.Database.ExecuteSqlRaw($"ALTER TABLE {Table} ALTER COLUMN [Description] NVARCHAR(1000) NOT NULL");

        // RegistrationNumber is optional in the current form. Do the check inside
        // SQL: SqlQueryRaw<string>().First() would alias the projection as [Value]
        // and fail on an unnamed scalar column with "Invalid column name 'Value'".
        db.Database.ExecuteSqlRaw("""
            IF EXISTS (
                SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = 'NgoApplications'
                  AND COLUMN_NAME = 'RegistrationNumber'
                  AND IS_NULLABLE = 'NO'
            )
                ALTER TABLE [dbo].[NgoApplications] ALTER COLUMN [RegistrationNumber] NVARCHAR(100) NULL
            """);

        DropLegacyColumn(db, columns, "ContactEmail");
        DropLegacyColumn(db, columns, "Mission");
        DropLegacyColumn(db, columns, "ReviewNote");

        EnsureIndexes(db);
    }

    private static void CreateTableIfMissing(AppDbContext db) =>
        db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.NgoApplications', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[NgoApplications] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [OrganizationName] NVARCHAR(150) NOT NULL,
                    [RegistrationNumber] NVARCHAR(100) NULL,
                    [ContactPerson] NVARCHAR(100) NOT NULL,
                    [Email] NVARCHAR(150) NOT NULL,
                    [Phone] NVARCHAR(20) NULL,
                    [City] NVARCHAR(80) NULL,
                    [Address] NVARCHAR(250) NULL,
                    [Website] NVARCHAR(250) NULL,
                    [Description] NVARCHAR(1000) NOT NULL,
                    [Status] NVARCHAR(20) NOT NULL,
                    [SubmittedOn] DATETIME2 NOT NULL,
                    [ReviewedOn] DATETIME2 NULL,
                    [ReviewedBy] NVARCHAR(100) NULL,
                    [RejectionReason] NVARCHAR(500) NULL,
                    [ApprovedNgoId] INT NULL
                );
            END
            """);

    private static HashSet<string> ReadColumns(AppDbContext db) =>
        new(db.Database.SqlQueryRaw<string>(
                "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'NgoApplications'")
            .ToList(), StringComparer.OrdinalIgnoreCase);

    // All identifiers below are hard-coded constants defined in this class; no user
    // input ever reaches these statements, so parameterisation does not apply.
#pragma warning disable EF1002
    private static void AddColumn(AppDbContext db, HashSet<string> columns, string name, string definition)
    {
        if (columns.Contains(name)) return;

        db.Database.ExecuteSqlRaw($"ALTER TABLE {Table} ADD [{name}] {definition}");
        columns.Add(name);
    }

    private static void CopyLegacyColumn(AppDbContext db, HashSet<string> columns, string legacy, string current)
    {
        if (!columns.Contains(legacy)) return;

        db.Database.ExecuteSqlRaw(
            $"UPDATE {Table} SET [{current}] = [{legacy}] WHERE [{current}] IS NULL AND [{legacy}] IS NOT NULL");
    }

    private static void DropLegacyColumn(AppDbContext db, HashSet<string> columns, string legacy)
    {
        if (!columns.Contains(legacy)) return;

        db.Database.ExecuteSqlRaw($"ALTER TABLE {Table} DROP COLUMN [{legacy}]");
        columns.Remove(legacy);
    }
#pragma warning restore EF1002

    private static void EnsureIndexes(AppDbContext db) =>
        db.Database.ExecuteSqlRaw("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes
                           WHERE name = 'IX_NgoApplications_Status'
                             AND object_id = OBJECT_ID('dbo.NgoApplications'))
                CREATE INDEX [IX_NgoApplications_Status] ON [dbo].[NgoApplications] ([Status]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes
                           WHERE name = 'IX_NgoApplications_Email'
                             AND object_id = OBJECT_ID('dbo.NgoApplications'))
                CREATE INDEX [IX_NgoApplications_Email] ON [dbo].[NgoApplications] ([Email]);
            """);

    // Upgrades existing databases so every Member row gets QR quick-donate columns
    // and backfills DonorCode + last saved card summary for existing members.
    public static void EnsureMemberQrColumns(AppDbContext db)
    {
        var memberColumns = new HashSet<string>(
            db.Database.SqlQueryRaw<string>(
                    "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Members'")
                .ToList(),
            StringComparer.OrdinalIgnoreCase);

#pragma warning disable EF1002
        void AddMemberCol(string name, string definition)
        {
            if (memberColumns.Contains(name)) return;
            db.Database.ExecuteSqlRaw($"ALTER TABLE [dbo].[Members] ADD [{name}] {definition}");
            memberColumns.Add(name);
        }

        AddMemberCol("DonorCode", "NVARCHAR(32) NULL");
        AddMemberCol("SavedCardHolderName", "NVARCHAR(100) NULL");
        AddMemberCol("SavedCardType", "NVARCHAR(20) NULL");
        AddMemberCol("SavedCardLast4", "NVARCHAR(4) NULL");
#pragma warning restore EF1002

        db.Database.ExecuteSqlRaw("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes
                           WHERE name = 'IX_Members_DonorCode'
                             AND object_id = OBJECT_ID('dbo.Members'))
                CREATE UNIQUE INDEX [IX_Members_DonorCode] ON [dbo].[Members] ([DonorCode]) WHERE [DonorCode] IS NOT NULL;
            """);

        // Backfill unique DonorCode for any existing member without one
        var membersWithoutCode = db.Members
            .Where(m => string.IsNullOrEmpty(m.DonorCode))
            .ToList();

        if (membersWithoutCode.Count > 0)
        {
            var existingCodes = new HashSet<string>(
                db.Members.Where(m => m.DonorCode != null).Select(m => m.DonorCode!).ToList(),
                StringComparer.OrdinalIgnoreCase);

            foreach (var member in membersWithoutCode)
            {
                string code;
                do
                {
                    code = DonorCodeGenerator.NewCode();
                } while (!existingCodes.Add(code));

                member.DonorCode = code;
            }
        }

        // Backfill masked saved card summary from each member's most recent successful donation
        var membersWithoutCard = db.Members
            .Where(m => m.SavedCardLast4 == null)
            .ToList();

        if (membersWithoutCard.Count > 0)
        {
            var latestCards = db.Donations
                .Where(d => d.Status == "Success" && d.CardLast4 != "")
                .OrderByDescending(d => d.DonatedOn)
                .Select(d => new { d.MemberId, d.CardHolderName, d.CardType, d.CardLast4 })
                .ToList()
                .GroupBy(d => d.MemberId)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var member in membersWithoutCard)
            {
                if (latestCards.TryGetValue(member.Id, out var card))
                {
                    member.SavedCardHolderName = card.CardHolderName;
                    member.SavedCardType = card.CardType;
                    member.SavedCardLast4 = card.CardLast4;
                }
            }
        }

        if (membersWithoutCode.Count > 0 || membersWithoutCard.Count > 0)
            db.SaveChanges();
    }

    // Saves the full card details with each donation so the member's card can be
    // reused (prefilled) on later donations from the standard and Zakat pages.
    public static void EnsureDonationCardColumns(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('dbo.Donations', 'CardNumber') IS NULL
                ALTER TABLE [dbo].[Donations] ADD [CardNumber] NVARCHAR(23) NULL;

            IF COL_LENGTH('dbo.Donations', 'ExpiryMonth') IS NULL
                ALTER TABLE [dbo].[Donations] ADD [ExpiryMonth] INT NULL;

            IF COL_LENGTH('dbo.Donations', 'ExpiryYear') IS NULL
                ALTER TABLE [dbo].[Donations] ADD [ExpiryYear] INT NULL;
            """);
    }

    // Adds the campaign columns (cover image and goal amount) to the Causes table of
    // databases created before campaigns existed. Does nothing if they are already there.
    public static void EnsureCauseCampaignColumns(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('dbo.Causes', 'ImagePath') IS NULL
                ALTER TABLE [dbo].[Causes] ADD [ImagePath] NVARCHAR(250) NULL;

            IF COL_LENGTH('dbo.Causes', 'GoalAmount') IS NULL
                ALTER TABLE [dbo].[Causes] ADD [GoalAmount] DECIMAL(18,2) NULL;
            """);
    }

    // Renames legacy "Programmes"/"ProgrammeInterests" tables (and FK column) to the
    // new "Programs"/"ProgramInterests" names for databases created before the rename.
    public static void EnsureProgramTables(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.Programmes', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Programs', N'U') IS NULL
                EXEC sp_rename N'dbo.Programmes', N'Programs';
            """);

        db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.ProgrammeInterests', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.ProgramInterests', N'U') IS NULL
                EXEC sp_rename N'dbo.ProgrammeInterests', N'ProgramInterests';
            """);

        // Rename the FK column if it still uses the old name.
        db.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('dbo.ProgramInterests', 'ProgrammeId') IS NOT NULL
               AND COL_LENGTH('dbo.ProgramInterests', 'ProgramId') IS NULL
                EXEC sp_rename N'dbo.ProgramInterests.ProgrammeId', N'ProgramId', N'COLUMN';
            """);
    }

    // Creates the Cities table (master list for city dropdowns) and seeds it with
    // the default program cities plus any city already used by programs, NGOs,
    // or NGO registration requests so nothing is lost on upgrade.
    public static void EnsureCitiesTable(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.Cities', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Cities] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [Name] NVARCHAR(80) NOT NULL
                );
            END
            """);

        db.Database.ExecuteSqlRaw("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes
                           WHERE name = 'IX_Cities_Name'
                             AND object_id = OBJECT_ID('dbo.Cities'))
                CREATE UNIQUE INDEX [IX_Cities_Name] ON [dbo].[Cities] ([Name]);
            """);

        // Seed the default program cities
        foreach (var name in new[] { "Hyderabad", "Islamabad", "Karachi", "Lahore" })
        {
            db.Database.ExecuteSqlRaw("""
                IF NOT EXISTS (SELECT 1 FROM [dbo].[Cities] WHERE [Name] = {0})
                    INSERT INTO [dbo].[Cities] ([Name]) VALUES ({0});
                """, name);
        }

        // Preserve any city already stored in existing data
        db.Database.ExecuteSqlRaw("""
            INSERT INTO [dbo].[Cities] ([Name])
            SELECT DISTINCT LTRIM(RTRIM([Location]))
            FROM [dbo].[Programs]
            WHERE [Location] IS NOT NULL AND LTRIM(RTRIM([Location])) <> ''
              AND NOT EXISTS (SELECT 1 FROM [dbo].[Cities] c WHERE c.[Name] = LTRIM(RTRIM([dbo].[Programs].[Location])));
            """);

        db.Database.ExecuteSqlRaw("""
            INSERT INTO [dbo].[Cities] ([Name])
            SELECT DISTINCT LTRIM(RTRIM([City]))
            FROM [dbo].[Ngos]
            WHERE [City] IS NOT NULL AND LTRIM(RTRIM([City])) <> ''
              AND NOT EXISTS (SELECT 1 FROM [dbo].[Cities] c WHERE c.[Name] = LTRIM(RTRIM([dbo].[Ngos].[City])));
            """);

        // NGO applications may exist even if the table was just created; guard with OBJECT_ID
        db.Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.NgoApplications', N'U') IS NOT NULL
            BEGIN
                INSERT INTO [dbo].[Cities] ([Name])
                SELECT DISTINCT LTRIM(RTRIM([City]))
                FROM [dbo].[NgoApplications]
                WHERE [City] IS NOT NULL AND LTRIM(RTRIM([City])) <> ''
                  AND NOT EXISTS (SELECT 1 FROM [dbo].[Cities] c WHERE c.[Name] = LTRIM(RTRIM([dbo].[NgoApplications].[City])));
            END
            """);
    }
}
