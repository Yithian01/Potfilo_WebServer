using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Potfilo.Web.Models.Auth;
using Potfilo.Web.Models.Characters;
using Potfilo.Web.Models.Items;

namespace Potfilo.Web.Data;

public sealed class GameDbContext(DbContextOptions<GameDbContext> options) : DbContext(options)
{
    private const string UtcNow = "strftime('%Y-%m-%d %H:%M:%f', 'now')";

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<CharacterClass> CharacterClasses => Set<CharacterClass>();
    public DbSet<Character> Characters => Set<Character>();
    public DbSet<EquipmentSlot> EquipmentSlots => Set<EquipmentSlot>();
    public DbSet<ItemDefinition> ItemDefinitions => Set<ItemDefinition>();
    public DbSet<DefinitionSlot> DefinitionSlots => Set<DefinitionSlot>();
    public DbSet<CharacterItem> CharacterItems => Set<CharacterItem>();
    public DbSet<AffixDefinition> AffixDefinitions => Set<AffixDefinition>();
    public DbSet<AffixDefinitionEffect> AffixDefinitionEffects => Set<AffixDefinitionEffect>();
    public DbSet<ItemAffix> ItemAffixes => Set<ItemAffix>();
    public DbSet<AffixModifier> AffixModifiers => Set<AffixModifier>();

    public async Task InitializeAsync()
    {
        await Database.EnsureCreatedAsync();

        // EnsureCreated does not add tables to existing databases.
        await Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS character_play_state (
                character_id TEXT PRIMARY KEY NOT NULL REFERENCES characters(character_id) ON DELETE CASCADE,
                invested_strength INTEGER NOT NULL,
                invested_dexterity INTEGER NOT NULL,
                invested_vitality INTEGER NOT NULL,
                invested_intelligence INTEGER NOT NULL,
                current_hp REAL NULL,
                current_mana REAL NULL,
                current_stamina REAL NULL
            )
            """);

        // EnsureCreated does not add columns to databases from older versions.
        await using var transaction = await Database.BeginTransactionAsync();
        var hasDeletedAt = await Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM pragma_table_info('accounts') WHERE name = 'deleted_at'").SingleAsync();
        if (hasDeletedAt == 0)
            await Database.ExecuteSqlRawAsync("ALTER TABLE accounts ADD COLUMN deleted_at TEXT NULL");

        await Database.ExecuteSqlRawAsync("""
            INSERT INTO character_classes (class_key, display_name, preview_key) VALUES
                ('warrior', '전사', 'default_mannequin'),
                ('rouge', '도적', 'default_mannequin'),
                ('mage', '마법사', 'default_mannequin')
            ON CONFLICT(class_key) DO NOTHING
            """);

        await transaction.CommitAsync();
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcTimestampConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var accounts = modelBuilder.Entity<Account>();
        accounts.HasKey(row => row.AccountId);
        accounts.HasIndex(row => row.NormalizedLogin).IsUnique();
        accounts.Property(row => row.IsEnabled).HasDefaultValue(true).HasSentinel(true);
        accounts.Property(row => row.CreatedAt).HasDefaultValueSql(UtcNow);

        var sessions = modelBuilder.Entity<AuthSession>();
        sessions.HasKey(row => row.SessionId);
        sessions.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.NoAction);
        sessions.HasIndex(row => row.AccountId).HasDatabaseName("ix_sessions_account");
        sessions.HasIndex(row => row.RefreshTokenHash).IsUnique();
        sessions.Property(row => row.IssuedAt).HasDefaultValueSql(UtcNow);
        sessions.ToTable(table =>
        {
            table.HasCheckConstraint("ck_sessions_expiry", "expires_at > issued_at");
            table.HasCheckConstraint("ck_sessions_token_hash", "typeof(refresh_token_hash) = 'blob' AND length(refresh_token_hash) = 32");
        });

        modelBuilder.Entity<CharacterClass>().HasKey(row => row.ClassKey);
        var characters = modelBuilder.Entity<Character>();
        modelBuilder.Entity<CharacterPlayState>().HasOne<Character>().WithOne()
            .HasForeignKey<CharacterPlayState>(state => state.CharacterId);
        characters.HasKey(row => row.CharacterId);
        characters.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.NoAction);
        characters.HasOne<CharacterClass>().WithMany().HasForeignKey(row => row.ClassKey).OnDelete(DeleteBehavior.NoAction);
        characters.HasIndex(row => new { row.AccountId, row.LastPlayedAt, row.CharacterId })
            .IsDescending(false, true, false).HasFilter("deleted_at IS NULL").HasDatabaseName("ix_roster");
        characters.Property(row => row.Level).HasDefaultValue(1).HasSentinel(1);
        characters.Property(row => row.Experience).HasDefaultValue(0L);
        characters.Property(row => row.Revision).HasDefaultValue(0L);
        characters.Property(row => row.CreatedAt).HasDefaultValueSql(UtcNow);
        characters.ToTable(table =>
        {
            table.HasCheckConstraint("ck_characters_level", "level >= 1");
            table.HasCheckConstraint("ck_characters_experience", "experience >= 0");
            table.HasCheckConstraint("ck_characters_revision", "revision >= 0");
        });

        var slots = modelBuilder.Entity<EquipmentSlot>();
        slots.HasKey(row => row.SlotKey);
        slots.HasIndex(row => row.UeSlotName).IsUnique();
        slots.HasData(
            new EquipmentSlot { SlotKey = "left_weapon", UeSlotName = "LeftWeapon" },
            new EquipmentSlot { SlotKey = "right_weapon", UeSlotName = "RightWeapon" },
            new EquipmentSlot { SlotKey = "left_ring", UeSlotName = "LeftRing" },
            new EquipmentSlot { SlotKey = "right_ring", UeSlotName = "RightRing" },
            new EquipmentSlot { SlotKey = "helmet", UeSlotName = "Helmet" },
            new EquipmentSlot { SlotKey = "armor", UeSlotName = "Armor" },
            new EquipmentSlot { SlotKey = "gloves", UeSlotName = "Gloves" },
            new EquipmentSlot { SlotKey = "boots", UeSlotName = "Boots" },
            new EquipmentSlot { SlotKey = "amulet", UeSlotName = "Amulet" },
            new EquipmentSlot { SlotKey = "belt", UeSlotName = "Belt" });

        var definitions = modelBuilder.Entity<ItemDefinition>();
        definitions.HasKey(row => row.DefinitionKey);
        definitions.HasIndex(row => row.UeAssetKey).IsUnique();
        definitions.Property(row => row.RequiredLevel).HasDefaultValue(1).HasSentinel(1);
        definitions.Property(row => row.TwoHanded).HasDefaultValue(false);
        definitions.ToTable(table =>
        {
            table.HasCheckConstraint("ck_item_definitions_level", "required_level >= 0");
            table.HasCheckConstraint("ck_item_definitions_grid", "grid_width > 0 AND grid_height > 0");
        });

        var allowedSlots = modelBuilder.Entity<DefinitionSlot>();
        allowedSlots.HasKey(row => new { row.DefinitionKey, row.SlotKey });
        allowedSlots.HasOne<ItemDefinition>().WithMany().HasForeignKey(row => row.DefinitionKey).OnDelete(DeleteBehavior.NoAction);
        allowedSlots.HasOne<EquipmentSlot>().WithMany().HasForeignKey(row => row.SlotKey).OnDelete(DeleteBehavior.NoAction);

        var items = modelBuilder.Entity<CharacterItem>();
        items.HasKey(row => row.ItemUid);
        items.HasOne<Character>().WithMany().HasForeignKey(row => row.CharacterId).OnDelete(DeleteBehavior.NoAction);
        items.HasOne<ItemDefinition>().WithMany().HasForeignKey(row => row.DefinitionKey).OnDelete(DeleteBehavior.NoAction);
        items.HasOne<DefinitionSlot>().WithMany().HasForeignKey(row => new { row.DefinitionKey, row.SlotKey }).OnDelete(DeleteBehavior.NoAction);
        items.HasIndex(row => new { row.CharacterId, row.SlotKey }).IsUnique()
            .HasFilter("slot_key IS NOT NULL").HasDatabaseName("ux_equipped_slot");
        items.HasIndex(row => new { row.CharacterId, row.Location }).HasDatabaseName("ix_items_character");
        items.Property(row => row.Quantity).HasDefaultValue(1).HasSentinel(1);
        items.ToTable(table =>
        {
            table.HasCheckConstraint("ck_character_items_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_character_items_level", "item_level >= 0");
            table.HasCheckConstraint("ck_character_items_location", """
                (location = 'equipped' AND slot_key IS NOT NULL AND grid_x IS NULL AND grid_y IS NULL)
                OR (location = 'bag' AND slot_key IS NULL AND grid_x IS NOT NULL AND grid_y IS NOT NULL AND grid_x >= 0 AND grid_y >= 0)
                """);
        });

        var affixDefinitions = modelBuilder.Entity<AffixDefinition>();
        affixDefinitions.HasKey(row => row.AffixKey);
        affixDefinitions.Property(row => row.IsEnabled).HasDefaultValue(true).HasSentinel(true);
        affixDefinitions.ToTable(table =>
        {
            table.HasCheckConstraint("ck_affix_definitions_kind", "affix_kind IN ('Prefix', 'Suffix')");
            table.HasCheckConstraint("ck_affix_definitions_level", "min_item_level >= 0 AND (max_item_level = 0 OR max_item_level >= min_item_level)");
            table.HasCheckConstraint("ck_affix_definitions_weight", "weight >= 0");
        });

        var affixEffects = modelBuilder.Entity<AffixDefinitionEffect>();
        affixEffects.HasKey(row => new { row.AffixKey, row.EffectNo });
        affixEffects.HasOne<AffixDefinition>().WithMany().HasForeignKey(row => row.AffixKey).OnDelete(DeleteBehavior.NoAction);
        affixEffects.ToTable(table =>
        {
            table.HasCheckConstraint("ck_affix_definition_effects_number", "effect_no >= 0");
            table.HasCheckConstraint("ck_affix_definition_effects_range", "min_value <= max_value");
        });

        var affixes = modelBuilder.Entity<ItemAffix>();
        affixes.HasKey(row => new { row.ItemUid, row.AffixNo });
        affixes.HasOne<CharacterItem>().WithMany(item => item.Affixes).HasForeignKey(row => row.ItemUid).OnDelete(DeleteBehavior.NoAction);
        affixes.HasOne<AffixDefinition>().WithMany().HasForeignKey(row => row.AffixRowKey).OnDelete(DeleteBehavior.NoAction);
        affixes.ToTable(table => table.HasCheckConstraint("ck_item_affixes_number", "affix_no >= 0"));

        var modifiers = modelBuilder.Entity<AffixModifier>();
        modifiers.HasKey(row => new { row.ItemUid, row.AffixNo, row.ModifierNo });
        modifiers.HasOne<ItemAffix>().WithMany(affix => affix.Modifiers).HasForeignKey(row => new { row.ItemUid, row.AffixNo }).OnDelete(DeleteBehavior.NoAction);
        modifiers.ToTable(table => table.HasCheckConstraint("ck_affix_modifiers_number", "modifier_no >= 0"));
    }

    private sealed class UtcTimestampConverter() : ValueConverter<DateTime, string>(
        value => (value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value)
            .ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
        value => DateTime.ParseExact(value, "yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal));
}
