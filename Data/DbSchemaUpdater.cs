using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Data;

public static class DbSchemaUpdater
{
    public static async Task EnsureLatestAsync(AppDbContext db)
    {
        await db.Database.OpenConnectionAsync();

        try
        {
            if (!await ColumnExistsAsync(db, "ServiceTickets", "ClosedAt"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ServiceTickets ADD COLUMN ClosedAt TEXT NULL;");
            }

            if (!await ColumnExistsAsync(db, "ServiceTickets", "CustomTags"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ServiceTickets ADD COLUMN CustomTags TEXT NOT NULL DEFAULT '';");
            }

            if (!await ColumnExistsAsync(db, "ServiceTickets", "LaborCost"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ServiceTickets ADD COLUMN LaborCost REAL NOT NULL DEFAULT 0;");
            }

            if (!await ColumnExistsAsync(db, "ServiceTickets", "PartsCost"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ServiceTickets ADD COLUMN PartsCost REAL NOT NULL DEFAULT 0;");
            }

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS KanbanBoards (
                    Id INTEGER NOT NULL CONSTRAINT PK_KanbanBoards PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    IsEmployeeBoard INTEGER NOT NULL DEFAULT 0,
                    OwnerEmployeeId INTEGER NULL,
                    CreatedAt TEXT NOT NULL
                );
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE UNIQUE INDEX IF NOT EXISTS IX_KanbanBoards_Name
                ON KanbanBoards (Name);
                """);

            if (!await ColumnExistsAsync(db, "KanbanBoards", "IsEmployeeBoard"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE KanbanBoards ADD COLUMN IsEmployeeBoard INTEGER NOT NULL DEFAULT 0;");
            }

            if (!await ColumnExistsAsync(db, "KanbanBoards", "OwnerEmployeeId"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE KanbanBoards ADD COLUMN OwnerEmployeeId INTEGER NULL;");
            }

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS KanbanCards (
                    Id INTEGER NOT NULL CONSTRAINT PK_KanbanCards PRIMARY KEY AUTOINCREMENT,
                    KanbanBoardId INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    Column INTEGER NOT NULL,
                    ServiceTicketId INTEGER NULL,
                    LinkedServiceTicketId INTEGER NULL,
                    AccentColor TEXT NOT NULL DEFAULT '',
                    LinkedTicketCodeSnapshot TEXT NULL,
                    IsTitleCustomized INTEGER NOT NULL DEFAULT 0,
                    CreatedBy TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    CONSTRAINT FK_KanbanCards_KanbanBoards_KanbanBoardId FOREIGN KEY (KanbanBoardId) REFERENCES KanbanBoards (Id) ON DELETE CASCADE,
                    CONSTRAINT FK_KanbanCards_ServiceTickets_ServiceTicketId FOREIGN KEY (ServiceTicketId) REFERENCES ServiceTickets (Id) ON DELETE SET NULL,
                    CONSTRAINT FK_KanbanCards_ServiceTickets_LinkedServiceTicketId FOREIGN KEY (LinkedServiceTicketId) REFERENCES ServiceTickets (Id) ON DELETE SET NULL
                );
                """);

            if (!await ColumnExistsAsync(db, "KanbanCards", "LinkedServiceTicketId"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE KanbanCards ADD COLUMN LinkedServiceTicketId INTEGER NULL;");
            }

            if (!await ColumnExistsAsync(db, "KanbanCards", "AccentColor"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE KanbanCards ADD COLUMN AccentColor TEXT NOT NULL DEFAULT '';");
            }

            if (!await ColumnExistsAsync(db, "KanbanCards", "LinkedTicketCodeSnapshot"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE KanbanCards ADD COLUMN LinkedTicketCodeSnapshot TEXT NULL;");
            }

            if (!await ColumnExistsAsync(db, "KanbanCards", "IsTitleCustomized"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE KanbanCards ADD COLUMN IsTitleCustomized INTEGER NOT NULL DEFAULT 0;");
            }

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE INDEX IF NOT EXISTS IX_KanbanCards_KanbanBoardId_Column
                ON KanbanCards (KanbanBoardId, Column);
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE UNIQUE INDEX IF NOT EXISTS IX_KanbanCards_ServiceTicketId
                ON KanbanCards (ServiceTicketId)
                WHERE ServiceTicketId IS NOT NULL;
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS KanbanCardHistoryEntries (
                    Id INTEGER NOT NULL CONSTRAINT PK_KanbanCardHistoryEntries PRIMARY KEY AUTOINCREMENT,
                    KanbanCardId INTEGER NOT NULL,
                    ServiceTicketId INTEGER NULL,
                    ActionType TEXT NOT NULL,
                    FromBoardName TEXT NULL,
                    ToBoardName TEXT NOT NULL,
                    Author TEXT NOT NULL,
                    CardTitleSnapshot TEXT NOT NULL DEFAULT '',
                    CreatedAt TEXT NOT NULL,
                    CONSTRAINT FK_KanbanCardHistoryEntries_KanbanCards_KanbanCardId FOREIGN KEY (KanbanCardId) REFERENCES KanbanCards (Id) ON DELETE CASCADE,
                    CONSTRAINT FK_KanbanCardHistoryEntries_ServiceTickets_ServiceTicketId FOREIGN KEY (ServiceTicketId) REFERENCES ServiceTickets (Id) ON DELETE SET NULL
                );
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE INDEX IF NOT EXISTS IX_KanbanCardHistoryEntries_KanbanCardId_CreatedAt
                ON KanbanCardHistoryEntries (KanbanCardId, CreatedAt);
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS KnowledgeBaseItems (
                    Id INTEGER NOT NULL CONSTRAINT PK_KnowledgeBaseItems PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    ItemType INTEGER NOT NULL,
                    ParentId INTEGER NULL,
                    IconKey TEXT NOT NULL DEFAULT '',
                    Causes TEXT NOT NULL DEFAULT '',
                    DiagnosticSteps TEXT NOT NULL DEFAULT '',
                    Tips TEXT NOT NULL DEFAULT '',
                    DisplayOrder INTEGER NOT NULL DEFAULT 0,
                    UpdatedBy TEXT NOT NULL DEFAULT '',
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL,
                    CONSTRAINT FK_KnowledgeBaseItems_KnowledgeBaseItems_ParentId FOREIGN KEY (ParentId) REFERENCES KnowledgeBaseItems (Id) ON DELETE CASCADE
                );
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE INDEX IF NOT EXISTS IX_KnowledgeBaseItems_ParentId_Title
                ON KnowledgeBaseItems (ParentId, Title);
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS ManagedTags (
                    Id INTEGER NOT NULL CONSTRAINT PK_ManagedTags PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    TicketTagValue INTEGER NULL,
                    IsDeleted INTEGER NOT NULL DEFAULT 0,
                    DisplayOrder INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL
                );
                """);

            if (!await ColumnExistsAsync(db, "ManagedTags", "TicketTagValue"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ManagedTags ADD COLUMN TicketTagValue INTEGER NULL;");
            }

            if (!await ColumnExistsAsync(db, "ManagedTags", "AccentColor"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ManagedTags ADD COLUMN AccentColor TEXT NOT NULL DEFAULT '';");
            }

            if (!await ColumnExistsAsync(db, "ManagedTags", "IsDeleted"))
            {
                await db.Database.ExecuteSqlRawAsync("ALTER TABLE ManagedTags ADD COLUMN IsDeleted INTEGER NOT NULL DEFAULT 0;");
            }

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE UNIQUE INDEX IF NOT EXISTS IX_ManagedTags_Name
                ON ManagedTags (Name);
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS DocumentTemplates (
                    Id INTEGER NOT NULL CONSTRAINT PK_DocumentTemplates PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Slug TEXT NOT NULL,
                    Kicker TEXT NOT NULL DEFAULT '',
                    Title TEXT NOT NULL,
                    UseEnglishLabels INTEGER NOT NULL DEFAULT 0,
                    PortalNote TEXT NOT NULL DEFAULT '',
                    PolicyLines TEXT NOT NULL DEFAULT '',
                    PrivacyTitle TEXT NOT NULL DEFAULT '',
                    PrivacyNotice TEXT NOT NULL DEFAULT '',
                    StaffSignatureLabel TEXT NOT NULL DEFAULT '',
                    CustomerSignatureLabel TEXT NOT NULL DEFAULT '',
                    DisplayOrder INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                );
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE UNIQUE INDEX IF NOT EXISTS IX_DocumentTemplates_Slug
                ON DocumentTemplates (Slug);
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS OnlineTicketInvites (
                    Id INTEGER NOT NULL CONSTRAINT PK_OnlineTicketInvites PRIMARY KEY AUTOINCREMENT,
                    Token TEXT NOT NULL,
                    Email TEXT NOT NULL,
                    CreatedBy TEXT NOT NULL DEFAULT '',
                    CreatedAt TEXT NOT NULL,
                    ExpiresAt TEXT NOT NULL,
                    UsedAt TEXT NULL,
                    CreatedTicketId INTEGER NULL,
                    CONSTRAINT FK_OnlineTicketInvites_ServiceTickets_CreatedTicketId FOREIGN KEY (CreatedTicketId) REFERENCES ServiceTickets (Id) ON DELETE SET NULL
                );
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE UNIQUE INDEX IF NOT EXISTS IX_OnlineTicketInvites_Token
                ON OnlineTicketInvites (Token);
                """);

            await db.Database.ExecuteSqlRawAsync(
                """
                UPDATE Customers
                SET PhoneNumber = '+48 ' || TRIM(PhoneNumber)
                WHERE PhoneNumber NOT LIKE '+%';
                """);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task<bool> ColumnExistsAsync(AppDbContext db, string tableName, string columnName)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = $"PRAGMA table_info({tableName});";

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (reader.GetString(1).Equals(columnName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
