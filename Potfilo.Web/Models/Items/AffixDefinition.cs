using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("affix_definitions")]
public sealed class AffixDefinition
{
    [Column("affix_key"), MaxLength(96)]
    public required string AffixKey { get; set; }

    [Column("affix_kind"), MaxLength(6)]
    public required string AffixKind { get; set; }

    [Column("display_name_source")]
    public required string DisplayNameSource { get; set; }

    [Column("group_id")]
    public required string GroupId { get; set; }

    [Column("min_item_level")]
    public int MinItemLevel { get; set; }

    [Column("max_item_level")]
    public int MaxItemLevel { get; set; }

    [Column("weight")]
    public int Weight { get; set; }

    [Column("allowed_item_types_json")]
    public required string AllowedItemTypesJson { get; set; }

    [Column("allowed_base_ids_json")]
    public required string AllowedBaseIdsJson { get; set; }

    [Column("allowed_qualities_json")]
    public required string AllowedQualitiesJson { get; set; }

    [Column("is_enabled")]
    public bool IsEnabled { get; set; } = true;
}
