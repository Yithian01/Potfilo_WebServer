using Microsoft.EntityFrameworkCore;

namespace Potfilo.Web.Data;

internal static class AffixSchemaUpgrade
{
    public static Task<int> EnsureDefinitionTablesAsync(GameDbContext db) => db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS affix_definitions (
            affix_key TEXT NOT NULL PRIMARY KEY,
            affix_kind TEXT NOT NULL CHECK (affix_kind IN ('Prefix', 'Suffix')),
            display_name_source TEXT NOT NULL,
            group_id TEXT NOT NULL,
            min_item_level INTEGER NOT NULL,
            max_item_level INTEGER NOT NULL,
            weight INTEGER NOT NULL CHECK (weight >= 0),
            allowed_item_types_json TEXT NOT NULL,
            allowed_base_ids_json TEXT NOT NULL,
            allowed_qualities_json TEXT NOT NULL,
            is_enabled INTEGER NOT NULL DEFAULT 1,
            CHECK (min_item_level >= 0 AND (max_item_level = 0 OR max_item_level >= min_item_level))
        );

        CREATE TABLE IF NOT EXISTS affix_definition_effects (
            affix_key TEXT NOT NULL REFERENCES affix_definitions(affix_key),
            effect_no INTEGER NOT NULL CHECK (effect_no >= 0),
            stat_key TEXT NOT NULL,
            operation_key TEXT NOT NULL,
            min_value REAL NOT NULL,
            max_value REAL NOT NULL,
            integer_roll INTEGER NOT NULL,
            PRIMARY KEY (affix_key, effect_no),
            CHECK (min_value <= max_value)
        );
        """);

    public static async Task EnsureItemAffixForeignKeyAsync(GameDbContext db)
    {
        var hasDefinitionForeignKey = await db.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value
            FROM pragma_foreign_key_list('item_affixes')
            WHERE "table" = 'affix_definitions' AND "from" = 'affix_row_key' AND "to" = 'affix_key'
            """).SingleAsync();
        if (hasDefinitionForeignKey != 0)
            return;

        var missingKey = await db.ItemAffixes
            .Where(row => !db.AffixDefinitions.Any(definition => definition.AffixKey == row.AffixRowKey))
            .Select(row => row.AffixRowKey).FirstOrDefaultAsync();
        if (missingKey is not null)
            throw new InvalidOperationException($"Cannot add the item affix foreign key. The saved affix key '{missingKey}' has no catalog definition.");

        // Rebuild the parent and child together so SQLite can enforce foreign keys throughout the upgrade.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE item_affixes_new (
                item_uid TEXT NOT NULL REFERENCES character_items(item_uid),
                affix_no INTEGER NOT NULL CHECK (affix_no >= 0),
                affix_row_key TEXT NOT NULL REFERENCES affix_definitions(affix_key),
                PRIMARY KEY (item_uid, affix_no)
            );

            CREATE TABLE affix_modifiers_new (
                item_uid TEXT NOT NULL,
                affix_no INTEGER NOT NULL,
                modifier_no INTEGER NOT NULL CHECK (modifier_no >= 0),
                stat_key TEXT NOT NULL,
                operation_key TEXT NOT NULL,
                stat_value REAL NOT NULL,
                PRIMARY KEY (item_uid, affix_no, modifier_no),
                FOREIGN KEY (item_uid, affix_no) REFERENCES item_affixes_new(item_uid, affix_no)
            );

            INSERT INTO item_affixes_new (item_uid, affix_no, affix_row_key)
                SELECT item_uid, affix_no, affix_row_key FROM item_affixes;
            INSERT INTO affix_modifiers_new (item_uid, affix_no, modifier_no, stat_key, operation_key, stat_value)
                SELECT item_uid, affix_no, modifier_no, stat_key, operation_key, stat_value FROM affix_modifiers;

            DROP TABLE affix_modifiers;
            DROP TABLE item_affixes;
            ALTER TABLE item_affixes_new RENAME TO item_affixes;
            ALTER TABLE affix_modifiers_new RENAME TO affix_modifiers;
            CREATE INDEX IX_item_affixes_affix_row_key ON item_affixes(affix_row_key);
            """);
    }
}
