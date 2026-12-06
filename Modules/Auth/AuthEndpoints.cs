using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NarrpratyApi.Middleware;

namespace NarrpratyApi.Modules.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth");

        // Public endpoints with strict rate limiting
        group.MapPost("/register", RegisterAsync)
            .WithName("AuthRegister")
            .WithSummary("Register a new user account and start an authenticated session")
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy)
            .Produces<AuthTokenResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", LoginAsync)
            .WithName("AuthLogin")
            .WithSummary("Authenticate with email and password (returns tokens or MFA challenge)")
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy)
            .Produces<LoginResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status423Locked);

        group.MapPost("/mfa/verify", VerifyMfaChallengeAsync)
            .WithName("AuthVerifyMfaChallenge")
            .WithSummary("Complete login MFA challenge using TOTP code or recovery code")
            .RequireRateLimiting(RateLimitingExtensions.MfaVerifyPolicy)
            .Produces<AuthTokenResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", RefreshTokenAsync)
            .WithName("AuthRefreshToken")
            .WithSummary("Rotate refresh/session tokens and issue a new post-quantum signed access token")
            .RequireRateLimiting(RateLimitingExtensions.AuthRefreshPolicy)
            .Produces<AuthTokenResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/forgot-password", ForgotPasswordAsync)
            .WithName("AuthForgotPassword")
            .WithSummary("Request a password reset token")
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy)
            .Produces<ForgotPasswordResponseDto>()
            .ProducesValidationProblem();

        group.MapPost("/reset-password", ResetPasswordAsync)
            .WithName("AuthResetPassword")
            .WithSummary("Reset password using a valid reset token and revoke all active sessions")
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        // Authenticated endpoints
        var protectedGroup = group.MapGroup("/")
            .RequireAuthorization();

        protectedGroup.MapGet("/me", GetCurrentUserAsync)
            .WithName("AuthGetCurrentUser")
            .WithSummary("Get current authenticated user profile")
            .Produces<AuthUserSummaryDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        protectedGroup.MapPost("/logout", LogoutAsync)
            .WithName("AuthLogout")
            .WithSummary("Logout and revoke the current session")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        protectedGroup.MapPost("/logout-all", LogoutAllAsync)
            .WithName("AuthLogoutAll")
            .WithSummary("Revoke all active sessions for the current user")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        protectedGroup.MapGet("/sessions", GetActiveSessionsAsync)
            .WithName("AuthGetSessions")
            .WithSummary("List all active sessions for the current user")
            .Produces<IReadOnlyList<SessionResponseDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        protectedGroup.MapDelete("/sessions/{sessionId:guid}", RevokeSessionAsync)
            .WithName("AuthRevokeSession")
            .WithSummary("Revoke a specific active session")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        protectedGroup.MapPost("/change-password", ChangePasswordAsync)
            .WithName("AuthChangePassword")
            .WithSummary("Change password for the authenticated user")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        protectedGroup.MapPost("/mfa/setup", SetupMfaAsync)
            .WithName("AuthSetupMfa")
            .WithSummary("Generate an AES-256-GCM encrypted TOTP secret and otpauth URI")
            .Produces<MfaSetupResponseDto>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        protectedGroup.MapPost("/mfa/enable", EnableMfaAsync)
            .WithName("AuthEnableMfa")
            .WithSummary("Verify TOTP code, enable MFA, and generate single-use recovery codes")
            .Produces<MfaEnableResponseDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        protectedGroup.MapPost("/mfa/disable", DisableMfaAsync)
            .WithName("AuthDisableMfa")
            .WithSummary("Disable MFA after verifying password (and optional TOTP code)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterDto dto,
        AuthValidator validator,
        IAuthService authService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var errors = validator.ValidateRegister(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.RegisterAsync(dto, GetIp(httpContext), GetUserAgent(httpContext), ct);
        return result.IsSuccess
            ? Results.Created("/api/auth/me", result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> LoginAsync(
        LoginDto dto,
        AuthValidator validator,
        IAuthService authService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var errors = validator.ValidateLogin(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.LoginAsync(dto, GetIp(httpContext), GetUserAgent(httpContext), ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> VerifyMfaChallengeAsync(
        MfaChallengeVerifyDto dto,
        AuthValidator validator,
        IAuthService authService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var errors = validator.ValidateMfaChallenge(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.VerifyMfaChallengeAsync(dto, GetIp(httpContext), GetUserAgent(httpContext), ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RefreshTokenAsync(
        RefreshTokenDto dto,
        AuthValidator validator,
        IAuthService authService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var errors = validator.ValidateRefresh(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.RefreshTokenAsync(dto, GetIp(httpContext), GetUserAgent(httpContext), ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> ForgotPasswordAsync(
        ForgotPasswordDto dto,
        AuthValidator validator,
        IAuthService authService,
        IHostEnvironment env,
        CancellationToken ct)
    {
        var errors = validator.ValidateForgotPassword(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.ForgotPasswordAsync(dto, env.IsDevelopment(), ct);
        return Results.Ok(result.Data);
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordDto dto,
        AuthValidator validator,
        IAuthService authService,
        CancellationToken ct)
    {
        var errors = validator.ValidateResetPassword(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.ResetPasswordAsync(dto, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
            return Results.Unauthorized();

        var result = await authService.GetCurrentUserAsync(userId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetSessionId(principal, out var sessionId))
            return Results.Unauthorized();

        var result = await authService.LogoutAsync(sessionId, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> LogoutAllAsync(
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
            return Results.Unauthorized();

        var result = await authService.LogoutAllSessionsAsync(userId, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetActiveSessionsAsync(
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId) || !TryGetSessionId(principal, out var sessionId))
            return Results.Unauthorized();

        var result = await authService.GetActiveSessionsAsync(userId, sessionId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RevokeSessionAsync(
        Guid sessionId,
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
            return Results.Unauthorized();

        var result = await authService.RevokeSessionAsync(userId, sessionId, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> ChangePasswordAsync(
        AuthChangePasswordDto dto,
        AuthValidator validator,
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId) || !TryGetSessionId(principal, out var sessionId))
            return Results.Unauthorized();

        var errors = validator.ValidateChangePassword(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await authService.ChangePasswordAsync(userId, sessionId, dto, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> SetupMfaAsync(
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
            return Results.Unauthorized();

        var result = await authService.SetupMfaAsync(userId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> EnableMfaAsync(
        EnableMfaDto dto,
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
            return Results.Unauthorized();

        var result = await authService.EnableMfaAsync(userId, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DisableMfaAsync(
        DisableMfaDto dto,
        ClaimsPrincipal principal,
        IAuthService authService,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
            return Results.Unauthorized();

        var result = await authService.DisableMfaAsync(userId, dto, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static bool TryGetSessionId(ClaimsPrincipal principal, out Guid sessionId) =>
        Guid.TryParse(principal.FindFirstValue(PostQuantumBearerAuthenticationHandler.SessionIdClaim), out sessionId);

    private static string? GetIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString();

    private static string? GetUserAgent(HttpContext context) =>
        context.Request.Headers.UserAgent.FirstOrDefault();

    private static IResult ToProblemResult(int statusCode, string? error) =>
        Results.Problem(detail: error ?? "An error occurred.", statusCode: statusCode);
}
