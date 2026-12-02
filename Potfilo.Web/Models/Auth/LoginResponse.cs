namespace Potfilo.Web.Models.Auth;

public sealed record LoginResponse(string TokenType, string AccessToken, long ExpiresIn, string RefreshToken);
