using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Characters;

[Table("character_classes")]
public sealed class CharacterClass
{
    internal const string StarterClassKey = "warrior";

    [Column("class_key")]
    [MaxLength(48)]
    public required string ClassKey { get; set; }

    [Column("display_name")]
    [MaxLength(64)]
    public required string DisplayName { get; set; }

    [Column("preview_key")]
    [MaxLength(96)]
    public required string PreviewKey { get; set; }
}
