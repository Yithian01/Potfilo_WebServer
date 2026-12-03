using Microsoft.EntityFrameworkCore;

namespace Potfilo.Web.Data;

internal static class CharacterSchemaUpgrade
{
    public static async Task RemoveAppearanceAsync(GameDbContext db)
    {
        if (!await HasAppearanceColumnAsync(db))
            return;

        var database = db.Database;
        await database.OpenConnectionAsync();
        try
        {
            // SQLite requires this connection setting to change before the table-rebuild transaction.
            await database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF");
            await using var transaction = await database.BeginTransactionAsync();
            if (!await HasAppearanceColumnAsync(db))
                return;

            var customAppearances = await database.SqlQueryRaw<int>("""
                SELECT COUNT(*) AS Value
                FROM characters
                WHERE EXISTS (SELECT 1 FROM json_each(characters.appearance_json))
                """).SingleAsync();
            if (customAppearances != 0)
                return; // Legacy databases with custom values can still serve the new roster response.

            await database.ExecuteSqlRawAsync("""
                CREATE TABLE characters_new (
                    character_id TEXT NOT NULL CONSTRAINT PK_characters PRIMARY KEY,
                    account_id TEXT NOT NULL,
                    class_key TEXT NOT NULL,
                    display_name TEXT NOT NULL,
                    level INTEGER NOT NULL DEFAULT 1,
                    experience INTEGER NOT NULL DEFAULT 0,
                    revision INTEGER NOT NULL DEFAULT 0,
                    created_at TEXT NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%f', 'now')),
                    last_played_at TEXT NULL,
                    deleted_at TEXT NULL,
                    CONSTRAINT ck_characters_level CHECK (level >= 1),
                    CONSTRAINT ck_characters_experience CHECK (experience >= 0),
                    CONSTRAINT ck_characters_revision CHECK (revision >= 0),
                    CONSTRAINT FK_characters_accounts_account_id FOREIGN KEY (account_id) REFERENCES accounts(account_id),
                    CONSTRAINT FK_characters_character_classes_class_key FOREIGN KEY (class_key) REFERENCES character_classes(class_key)
                );

                INSERT INTO characters_new
                    (character_id, account_id, class_key, display_name, level, experience, revision, created_at, last_played_at, deleted_at)
                SELECT character_id, account_id, class_key, display_name, level, experience, revision, created_at, last_played_at, deleted_at
                FROM characters;

                DROP TABLE characters;
                ALTER TABLE characters_new RENAME TO characters;
                CREATE INDEX IX_characters_class_key ON characters(class_key);
                CREATE INDEX ix_roster ON characters(account_id, last_played_at DESC, character_id) WHERE deleted_at IS NULL;
                """);

            var foreignKeyErrors = await database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM pragma_foreign_key_check").SingleAsync();
            if (foreignKeyErrors != 0)
                throw new InvalidOperationException("The character schema upgrade would break existing foreign keys.");

            await transaction.CommitAsync();
        }
        finally
        {
            try
            {
                await database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON");
            }
            finally
            {
                await database.CloseConnectionAsync();
            }
        }
    }

    private static async Task<bool> HasAppearanceColumnAsync(GameDbContext db) =>
        await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('characters') WHERE name = 'appearance_json'").SingleAsync() != 0;
}
