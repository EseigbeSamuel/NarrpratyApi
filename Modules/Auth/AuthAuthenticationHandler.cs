using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NarrpratyApi.Data;

namespace NarrpratyApi.Modules.Auth;

public class PostQuantumBearerAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IAuthCryptoService crypto,
    AppDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "PostQuantumBearer";
    public const string SessionIdClaim = "sid";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return AuthenticateResult.NoResult();

        var headerValue = authHeader.ToString();
        if (!headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = headerValue["Bearer ".Length..].Trim();
        var claims = crypto.ValidateAccessToken(token);
        if (claims is null)
            return AuthenticateResult.Fail("Invalid or expired access token.");

        var now = DateTimeOffset.UtcNow;
        var sessionActive = await db.UserSessions
            .AsNoTracking()
            .AnyAsync(s =>
                s.Id == claims.SessionId &&
                s.UserId == claims.UserId &&
                !s.IsRevoked &&
                s.ExpiresAt > now,
                Context.RequestAborted);

        if (!sessionActive)
            return AuthenticateResult.Fail("Session has been revoked or expired.");

        var identityClaims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, claims.UserId.ToString()),
            new Claim(ClaimTypes.Name, claims.Email),
            new Claim(ClaimTypes.Email, claims.Email),
            new Claim(ClaimTypes.Role, claims.Role),
            new Claim(SessionIdClaim, claims.SessionId.ToString())
        };

        var identity = new ClaimsIdentity(identityClaims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }
}
