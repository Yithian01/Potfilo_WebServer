using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("affix_definition_effects")]
public sealed class AffixDefinitionEffect
{
    [Column("affix_key"), MaxLength(96)]
    public required string AffixKey { get; set; }

    [Column("effect_no")]
    public int EffectNo { get; set; }

    [Column("stat_key"), MaxLength(64)]
    public required string StatKey { get; set; }

    [Column("operation_key"), MaxLength(32)]
    public required string OperationKey { get; set; }

    [Column("min_value")]
    public double MinValue { get; set; }

    [Column("max_value")]
    public double MaxValue { get; set; }

    [Column("integer_roll")]
    public bool IntegerRoll { get; set; }
}
