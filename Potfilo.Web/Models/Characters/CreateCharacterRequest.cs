using System.ComponentModel.DataAnnotations;

namespace Potfilo.Web.Models.Characters;

public sealed class CreateCharacterRequest
{
    private string displayName = string.Empty;

    [Required]
    [StringLength(48, MinimumLength = 2)]
    public required string DisplayName
    {
        get => displayName;
        init => displayName = value?.Trim() ?? string.Empty;
    }

    [Required]
    [StringLength(48)]
    public required string ClassKey { get; init; }
}
