using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Models.Items;

namespace Potfilo.Web.Data;

internal static class AffixCatalogSeeder
{
    public static async Task SeedAsync(GameDbContext db)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "ItemCatalog", "affixes.json");
        await using var file = File.OpenRead(path);
        var catalog = await JsonSerializer.DeserializeAsync<Dictionary<string, CatalogAffix>>(
            file, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("The affix catalog is empty.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        await AffixSchemaUpgrade.EnsureDefinitionTablesAsync(db);

        var existingKeys = (await db.AffixDefinitions.Select(row => row.AffixKey).ToListAsync())
            .ToHashSet(StringComparer.Ordinal);
        foreach (var (key, rule) in catalog)
        {
            if (existingKeys.Contains(key))
                continue;

            db.AffixDefinitions.Add(new AffixDefinition
            {
                AffixKey = key,
                AffixKind = rule.AffixKind,
                DisplayNameSource = rule.DisplayName,
                GroupId = rule.GroupId,
                MinItemLevel = rule.MinItemLevel,
                MaxItemLevel = rule.MaxItemLevel,
                Weight = rule.Weight,
                AllowedItemTypesJson = JsonSerializer.Serialize(rule.AllowedItemTypes),
                AllowedBaseIdsJson = JsonSerializer.Serialize(rule.AllowedBaseIds),
                AllowedQualitiesJson = JsonSerializer.Serialize(rule.AllowedQualities),
            });

            for (var index = 0; index < rule.Effects.Length; index++)
            {
                var effect = rule.Effects[index];
                db.AffixDefinitionEffects.Add(new AffixDefinitionEffect
                {
                    AffixKey = key,
                    EffectNo = index,
                    StatKey = effect.StatType,
                    OperationKey = effect.Operation,
                    MinValue = effect.MinValue,
                    MaxValue = effect.MaxValue,
                    IntegerRoll = effect.IntegerRoll,
                });
            }
        }

        await db.SaveChangesAsync();
        await AffixSchemaUpgrade.EnsureItemAffixForeignKeyAsync(db);
        await transaction.CommitAsync();
    }

    private sealed record CatalogAffix(string AffixKind, string DisplayName, string GroupId, int MinItemLevel,
        int MaxItemLevel, int Weight, string[] AllowedItemTypes, string[] AllowedBaseIds, string[] AllowedQualities,
        CatalogEffect[] Effects);

    private sealed record CatalogEffect(string StatType, string Operation, double MinValue, double MaxValue,
        [property: JsonPropertyName("bIntegerRoll")] bool IntegerRoll);
}
