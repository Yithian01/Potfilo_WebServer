using System.ComponentModel.DataAnnotations;

namespace Potfilo.Web.Models.Auth;

public sealed class RegisterRequest
{
    [Required]
    [StringLength(128)]
    public required string UserName { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 15)]
    public required string Password { get; init; }
}
