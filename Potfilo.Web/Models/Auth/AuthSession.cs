using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Potfilo.Web.Models.Auth;

[Table("auth_sessions")]
public sealed class AuthSession
{
    [Column("session_id")]
    public Guid SessionId { get; set; }

    [Column("account_id")]
    public Guid AccountId { get; set; }

    [Column("refresh_token_hash")]
    [MaxLength(32)]
    public required byte[] RefreshTokenHash { get; set; }

    [Column("issued_at")]
    public DateTime IssuedAt { get; set; }

    [Column("expires_at")]
    public DateTime ExpiresAt { get; set; }

    [Column("revoked_at")]
    public DateTime? RevokedAt { get; set; }
}
