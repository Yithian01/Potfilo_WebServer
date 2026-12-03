using System.ComponentModel.DataAnnotations;

namespace Potfilo.Web.Models.Characters;

public sealed class CreateCharacterRequest
{
    [Required]
    [StringLength(48)]
    public required string DisplayName { get; init; }

    [Required]
    [StringLength(48)]
    public required string ClassKey { get; init; }
}
