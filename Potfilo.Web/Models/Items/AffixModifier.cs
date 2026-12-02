using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("affix_modifiers")]
public sealed class AffixModifier
{
    [Column("item_uid")]
    public Guid ItemUid { get; set; }

    [Column("affix_no")]
    public short AffixNo { get; set; }

    [Column("modifier_no")]
    public short ModifierNo { get; set; }

    [Column("stat_key")]
    [MaxLength(64)]
    public required string StatKey { get; set; }

    [Column("operation_key")]
    [MaxLength(32)]
    public required string OperationKey { get; set; }

    [Column("stat_value")]
    public double StatValue { get; set; }
}
