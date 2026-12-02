using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Auth;

[Table("accounts")]
public sealed class Account
{
    [Column("account_id")]
    public Guid AccountId { get; set; }

    [Column("login_name")]
    [MaxLength(128)]
    public required string LoginName { get; set; }

    [Column("normalized_login")]
    [MaxLength(128)]
    public required string NormalizedLogin { get; set; }

    [Column("password_hash")]
    [MaxLength(512)]
    public required string PasswordHash { get; set; }

    [Column("is_enabled")]
    public bool IsEnabled { get; set; } = true;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }
}
