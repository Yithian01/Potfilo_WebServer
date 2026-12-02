using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Characters;

[Table("characters")]
public sealed class Character
{
    [Column("character_id")]
    public Guid CharacterId { get; set; }

    [Column("account_id")]
    public Guid AccountId { get; set; }

    [Column("class_key")]
    [MaxLength(48)]
    public required string ClassKey { get; set; }

    [Column("display_name")]
    [MaxLength(48)]
    public required string DisplayName { get; set; }

    [Column("level")]
    public int Level { get; set; } = 1;

    [Column("experience")]
    public long Experience { get; set; }

    [Column("appearance_json")]
    public string AppearanceJson { get; set; } = "{}";

    [Column("revision")]
    public long Revision { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("last_played_at")]
    public DateTime? LastPlayedAt { get; set; }

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }
}
