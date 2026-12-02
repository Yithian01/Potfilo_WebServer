using System.ComponentModel.DataAnnotations;

namespace Potfilo.Web.Models.Auth;

public sealed class WithdrawRequest
{
    [Required]
    [StringLength(128)]
    public required string Password { get; init; }
}
