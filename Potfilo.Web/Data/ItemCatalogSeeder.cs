using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Models.Items;

namespace Potfilo.Web.Data;

internal static class ItemCatalogSeeder
{
    public static async Task SeedAsync(GameDbContext db)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "ItemCatalog", "item-definitions.json");
        await using var file = File.OpenRead(path);
        var definitions = await JsonSerializer.DeserializeAsync<CatalogDefinition[]>(file,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("The item definition catalog is empty.");

        await using var transaction = await db.Database.BeginTransactionAsync();
        var definitionKeys = (await db.ItemDefinitions.Select(row => row.DefinitionKey).ToListAsync())
            .ToHashSet(StringComparer.Ordinal);
        var slotKeys = (await db.DefinitionSlots.Select(row => new { row.DefinitionKey, row.SlotKey }).ToListAsync())
            .Select(row => (row.DefinitionKey, row.SlotKey)).ToHashSet();

        foreach (var definition in definitions)
        {
            // Keep unfinished grid sizes in the source catalog until they can be placed in inventory.
            if (definition.GridWidth <= 0 || definition.GridHeight <= 0)
                continue;

            if (definitionKeys.Add(definition.DefinitionKey))
            {
                db.ItemDefinitions.Add(new ItemDefinition
                {
                    DefinitionKey = definition.DefinitionKey,
                    UeAssetKey = definition.UeAssetKey,
                    RequiredLevel = definition.RequiredLevel,
                    TwoHanded = definition.TwoHanded,
                    GridWidth = definition.GridWidth,
                    GridHeight = definition.GridHeight,
                });
            }

            foreach (var slotKey in definition.SlotKeys)
            {
                if (slotKeys.Add((definition.DefinitionKey, slotKey)))
                {
                    db.DefinitionSlots.Add(new DefinitionSlot
                    {
                        DefinitionKey = definition.DefinitionKey,
                        SlotKey = slotKey,
                    });
                }
            }
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private sealed record CatalogDefinition(string DefinitionKey, string UeAssetKey, int RequiredLevel,
        bool TwoHanded, short GridWidth, short GridHeight, string[] SlotKeys);
}
