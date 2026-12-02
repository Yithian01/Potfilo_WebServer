using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("item_definitions")]
public sealed class ItemDefinition
{
    [Column("definition_key")]
    [MaxLength(96)]
    public required string DefinitionKey { get; set; }

    [Column("ue_asset_key")]
    [MaxLength(256)]
    public required string UeAssetKey { get; set; }

    [Column("required_level")]
    public int RequiredLevel { get; set; } = 1;

    [Column("two_handed")]
    public bool TwoHanded { get; set; }

    [Column("grid_width")]
    public short GridWidth { get; set; }

    [Column("grid_height")]
    public short GridHeight { get; set; }
}
