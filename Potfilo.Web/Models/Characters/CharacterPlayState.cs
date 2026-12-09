using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Characters;

[Table("character_play_state")]
public sealed class CharacterPlayState
{
    [Key, Column("character_id")]
    public Guid CharacterId { get; set; }

    [Column("invested_strength")]
    public int InvestedStrength { get; set; }
    [Column("invested_dexterity")]
    public int InvestedDexterity { get; set; }
    [Column("invested_vitality")]
    public int InvestedVitality { get; set; }
    [Column("invested_intelligence")]
    public int InvestedIntelligence { get; set; }

    [Column("current_hp")]
    public double? CurrentHp { get; set; }
    [Column("current_mana")]
    public double? CurrentMana { get; set; }
    [Column("current_stamina")]
    public double? CurrentStamina { get; set; }
}
