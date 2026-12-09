using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("item_affixes")]
public sealed class ItemAffix
{
    public List<AffixModifier> Modifiers { get; } = [];

    [Column("item_uid")]
    public Guid ItemUid { get; set; }

    [Column("affix_no")]
    public short AffixNo { get; set; }

    [Column("affix_row_key")]
    [MaxLength(96)]
    public required string AffixRowKey { get; set; }
}
