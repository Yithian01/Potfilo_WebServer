using System.ComponentModel.DataAnnotations;

namespace Potfilo.Web.Models.Auth;

public sealed class RefreshRequest
{
    [Required]
    [StringLength(43, MinimumLength = 43)]
    public required string RefreshToken { get; init; }
}
