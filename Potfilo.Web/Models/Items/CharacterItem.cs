using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("character_items")]
public sealed class CharacterItem
{
    public List<ItemAffix> Affixes { get; } = [];

    [Column("item_uid")]
    public Guid ItemUid { get; set; }

    [Column("character_id")]
    public Guid CharacterId { get; set; }

    [Column("definition_key")]
    [MaxLength(96)]
    public required string DefinitionKey { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; } = 1;

    [Column("item_level")]
    public int ItemLevel { get; set; }

    [Column("quality_key")]
    [MaxLength(32)]
    public required string QualityKey { get; set; }

    [Column("location")]
    [MaxLength(8)]
    public required string Location { get; set; }

    [Column("slot_key")]
    [MaxLength(24)]
    public string? SlotKey { get; set; }

    [Column("grid_x")]
    public short? GridX { get; set; }

    [Column("grid_y")]
    public short? GridY { get; set; }
}
