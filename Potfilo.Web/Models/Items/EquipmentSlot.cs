using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Items;

[Table("equipment_slots")]
public sealed class EquipmentSlot
{
    [Column("slot_key")]
    [MaxLength(24)]
    public required string SlotKey { get; set; }

    [Column("ue_slot_name")]
    [MaxLength(32)]
    public required string UeSlotName { get; set; }
}
