using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("definition_slots")]
public sealed class DefinitionSlot
{
    [Column("definition_key")]
    [MaxLength(96)]
    public required string DefinitionKey { get; set; }

    [Column("slot_key")]
    [MaxLength(24)]
    public required string SlotKey { get; set; }
}
