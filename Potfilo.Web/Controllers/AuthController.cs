using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Potfilo.Web.Data;
using Potfilo.Web.Models.Auth;

namespace Potfilo.Web.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(GameDbContext db, IPasswordHasher<Account> passwordHasher) : ControllerBase
{
    private const int SqliteConstraintUnique = 2067;
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(14);

    [HttpPost("register")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest request, CancellationToken cancellation)
    {
        var loginName = request.UserName.Trim();
        var account = new Account
        {
            AccountId = Guid.NewGuid(),
            LoginName = loginName,
            NormalizedLogin = loginName.ToUpperInvariant(),
            PasswordHash = string.Empty,
        };
        account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
        db.Accounts.Add(account);

        try
        {
            await db.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException exception) when
            (exception.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique })
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "This login name is already in use.");
        }

        return StatusCode(StatusCodes.Status201Created, new RegisterResponse(account.AccountId, account.LoginName));
    }

    [HttpPost("login")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request,
        [FromServices] IOptionsMonitor<BearerTokenOptions> tokenOptions, CancellationToken cancellation)
    {
        var normalizedLogin = request.UserName.Trim().ToUpperInvariant();
        var account = await db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(row => row.NormalizedLogin == normalizedLogin, cancellation);
        if (account is null || !account.IsEnabled || account.DeletedAt is not null ||
            passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (!await db.Accounts.AnyAsync(row => row.AccountId == account.AccountId &&
            row.IsEnabled && row.DeletedAt == null, cancellation))
            return Unauthorized();

        var now = DateTime.UtcNow;
        var response = CreateTokenResponse(account.AccountId, tokenOptions.Get(BearerTokenDefaults.AuthenticationScheme));
        db.AuthSessions.Add(new AuthSession
        {
            AccountId = account.AccountId,
            RefreshTokenHash = HashRefreshToken(response.RefreshToken),
            IssuedAt = now,
            ExpiresAt = now.Add(RefreshTokenLifetime),
        });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Ok(response);
    }

    [HttpPost("refresh")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<LoginResponse>> Refresh(RefreshRequest request,
        [FromServices] IOptionsMonitor<BearerTokenOptions> tokenOptions, CancellationToken cancellation)
    {
        var presentedHash = HashRefreshToken(request.RefreshToken);
        var now = DateTime.UtcNow;
        var eligibleSession = db.AuthSessions.Where(session =>
            session.RefreshTokenHash == presentedHash && session.RevokedAt == null && session.ExpiresAt > now &&
            db.Accounts.Any(account => account.AccountId == session.AccountId && account.IsEnabled && account.DeletedAt == null));
        var accountId = await eligibleSession.Select(session => (Guid?)session.AccountId).SingleOrDefaultAsync(cancellation);
        if (accountId is not Guid id)
            return Unauthorized();

        var response = CreateTokenResponse(id, tokenOptions.Get(BearerTokenDefaults.AuthenticationScheme));
        var replacementHash = HashRefreshToken(response.RefreshToken);
        now = DateTime.UtcNow;
        // Recheck the old hash in the UPDATE so concurrent requests can redeem it only once.
        var updated = await eligibleSession.ExecuteUpdateAsync(update => update
            .SetProperty(session => session.RefreshTokenHash, replacementHash), cancellation);
        if (updated == 0)
            return Unauthorized();

        return Ok(response);
    }

    [Authorize]
    [HttpPost("withdraw")]
    public async Task<IActionResult> Withdraw(WithdrawRequest request, CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var activeAccount = db.Accounts.Where(row => row.AccountId == accountId && row.IsEnabled && row.DeletedAt == null);
        var account = await activeAccount.AsNoTracking().SingleOrDefaultAsync(cancellation);
        if (account is null ||
            passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized();

        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var updated = await activeAccount.ExecuteUpdateAsync(update => update
            .SetProperty(row => row.IsEnabled, false)
            .SetProperty(row => row.DeletedAt, now), cancellation);
        if (updated == 0)
            return Unauthorized();

        await db.AuthSessions.Where(row => row.AccountId == accountId && row.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.RevokedAt, now), cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    private static LoginResponse CreateTokenResponse(Guid accountId, BearerTokenOptions options)
    {
        const string scheme = BearerTokenDefaults.AuthenticationScheme;
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, accountId.ToString())], scheme);
        var properties = new AuthenticationProperties
        {
            ExpiresUtc = DateTimeOffset.UtcNow.Add(options.BearerTokenExpiration),
        };
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, scheme);
        var refreshToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return new LoginResponse("Bearer", options.BearerTokenProtector.Protect(ticket),
            (long)options.BearerTokenExpiration.TotalSeconds, refreshToken);
    }

    private static byte[] HashRefreshToken(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
