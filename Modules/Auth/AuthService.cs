using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NarrpratyApi.Common;
using NarrpratyApi.Data;
using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Modules.Auth;

public class AuthService(
    AppDbContext db,
    IAuthCryptoService crypto,
    IOptions<AuthOptions> options,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly AuthOptions _options = options.Value;

    public async Task<ServiceResult<AuthTokenResponseDto>> RegisterAsync(
        RegisterDto dto,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var exists = await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == normalizedEmail, ct);
        if (exists)
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status409Conflict, $"An account with email '{normalizedEmail}' already exists.");

        var now = DateTimeOffset.UtcNow;
        var user = new UserModal
        {
            Id = Guid.NewGuid(),
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim(),
            PortfolioName = string.IsNullOrWhiteSpace(dto.PortfolioName) ? null : dto.PortfolioName.Trim(),
            PasswordHash = crypto.HashPassword(dto.Password),
            Role = UserRole.PortfolioManager,
            Status = UserStatus.Active,
            CreatedAt = now,
            UpdatedAt = now,
            LastLoginAt = now
        };

        db.Users.Add(user);
        var tokens = await CreateSessionAndTokensAsync(user, dto.DeviceName, ipAddress, userAgent, ct);

        logger.LogInformation("User {UserId} registered and started session {SessionId}", user.Id, tokens.SessionId);
        return ServiceResult<AuthTokenResponseDto>.Created(tokens);
    }

    public async Task<ServiceResult<LoginResponseDto>> LoginAsync(
        LoginDto dto,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null)
        {
            logger.LogWarning("Failed login attempt for unknown email {Email} from {IpAddress}", normalizedEmail, ipAddress);
            return ServiceResult<LoginResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Invalid email or password.");
        }

        if (user.Status != UserStatus.Active)
        {
            logger.LogWarning("Blocked login for user {UserId} with status {Status}", user.Id, user.Status);
            return ServiceResult<LoginResponseDto>.Fail(StatusCodes.Status403Forbidden, $"Account is {user.Status}.");
        }

        var now = DateTimeOffset.UtcNow;
        if (user.LockoutEndAt.HasValue && user.LockoutEndAt.Value > now)
        {
            logger.LogWarning("Locked out login attempt for user {UserId} until {LockoutEndAt}", user.Id, user.LockoutEndAt);
            return ServiceResult<LoginResponseDto>.Fail(StatusCodes.Status423Locked, "Account is temporarily locked due to too many failed login attempts.");
        }

        if (!crypto.VerifyPassword(dto.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= _options.MaxFailedLoginAttempts)
            {
                user.LockoutEndAt = now.AddMinutes(_options.LockoutMinutes);
                logger.LogWarning("User {UserId} locked out until {LockoutEndAt} after {Attempts} failed attempts", user.Id, user.LockoutEndAt, user.FailedLoginAttempts);
            }

            await db.SaveChangesAsync(ct);
            return ServiceResult<LoginResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Invalid email or password.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;

        if (user.MfaEnabled)
        {
            var rawChallengeToken = crypto.GenerateOpaqueToken(32);
            var challenge = new MfaChallengeModel
            {
                UserId = user.Id,
                ChallengeTokenHash = crypto.HashToken(rawChallengeToken),
                IpAddress = ipAddress,
                UserAgent = userAgent,
                ExpiresAt = now.AddMinutes(_options.MfaChallengeMinutes),
                CreatedAt = now
            };

            db.MfaChallenges.Add(challenge);
            await db.SaveChangesAsync(ct);

            logger.LogInformation("MFA challenge issued for user {UserId}", user.Id);
            return ServiceResult<LoginResponseDto>.Ok(new LoginResponseDto(
                RequiresMfa: true,
                MfaChallengeToken: rawChallengeToken,
                MfaChallengeExpiresAt: challenge.ExpiresAt,
                Tokens: null));
        }

        user.LastLoginAt = now;
        var tokens = await CreateSessionAndTokensAsync(user, dto.DeviceName, ipAddress, userAgent, ct);

        logger.LogInformation("User {UserId} logged in with session {SessionId}", user.Id, tokens.SessionId);
        return ServiceResult<LoginResponseDto>.Ok(new LoginResponseDto(
            RequiresMfa: false,
            MfaChallengeToken: null,
            MfaChallengeExpiresAt: null,
            Tokens: tokens));
    }

    public async Task<ServiceResult<AuthTokenResponseDto>> VerifyMfaChallengeAsync(
        MfaChallengeVerifyDto dto,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var challengeHash = crypto.HashToken(dto.MfaChallengeToken.Trim());
        var now = DateTimeOffset.UtcNow;

        var challenge = await db.MfaChallenges
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.ChallengeTokenHash == challengeHash, ct);

        if (challenge is null || challenge.CompletedAt.HasValue || challenge.ExpiresAt <= now)
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Invalid or expired MFA challenge.");

        var user = challenge.User;
        if (!user.MfaEnabled || string.IsNullOrWhiteSpace(user.MfaSecretEncrypted))
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status400BadRequest, "MFA is not configured for this account.");

        var verified = false;
        if (!string.IsNullOrWhiteSpace(dto.Code))
        {
            var secret = crypto.DecryptSecret(user.MfaSecretEncrypted);
            verified = crypto.VerifyTotpCode(secret, dto.Code);
        }
        else if (!string.IsNullOrWhiteSpace(dto.RecoveryCode))
        {
            var codeHash = crypto.HashToken(dto.RecoveryCode.Trim().ToUpperInvariant());
            var recoveryCode = await db.MfaRecoveryCodes
                .FirstOrDefaultAsync(r => r.UserId == user.Id && r.CodeHash == codeHash && !r.IsUsed, ct);

            if (recoveryCode is not null)
            {
                recoveryCode.IsUsed = true;
                recoveryCode.UsedAt = now;
                verified = true;
                logger.LogWarning("User {UserId} used an MFA recovery code", user.Id);
            }
        }

        if (!verified)
        {
            logger.LogWarning("Invalid MFA verification attempt for user {UserId}", user.Id);
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Invalid MFA verification code.");
        }

        challenge.CompletedAt = now;
        user.LastLoginAt = now;

        var tokens = await CreateSessionAndTokensAsync(user, dto.DeviceName, ipAddress, userAgent, ct);
        logger.LogInformation("User {UserId} completed MFA and started session {SessionId}", user.Id, tokens.SessionId);

        return ServiceResult<AuthTokenResponseDto>.Ok(tokens);
    }

    public async Task<ServiceResult<AuthTokenResponseDto>> RefreshTokenAsync(
        RefreshTokenDto dto,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct = default)
    {
        var refreshHash = crypto.HashToken(dto.RefreshToken.Trim());
        var now = DateTimeOffset.UtcNow;

        var session = await db.UserSessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == refreshHash, ct);

        if (session is null)
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Invalid refresh token.");

        if (session.IsRevoked)
        {
            // Refresh token reuse detection: revoke the whole token family
            await RevokeTokenFamilyAsync(session.TokenFamilyId, "RefreshTokenReuseDetected", ct);
            logger.LogCritical("Refresh token reuse detected for user {UserId}, token family {TokenFamilyId} revoked", session.UserId, session.TokenFamilyId);
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Session has been revoked.");
        }

        if (session.ExpiresAt <= now || session.LastUsedAt.AddDays(_options.SessionIdleTimeoutDays) <= now)
        {
            session.IsRevoked = true;
            session.RevokedAt = now;
            session.RevokedReason = "Expired";
            await db.SaveChangesAsync(ct);
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Refresh token has expired.");
        }

        if (!string.IsNullOrWhiteSpace(dto.SessionToken))
        {
            var sessionTokenHash = crypto.HashToken(dto.SessionToken.Trim());
            if (!string.Equals(session.SessionTokenHash, sessionTokenHash, StringComparison.Ordinal))
                return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status401Unauthorized, "Invalid session token.");
        }

        if (session.User.Status != UserStatus.Active)
            return ServiceResult<AuthTokenResponseDto>.Fail(StatusCodes.Status403Forbidden, $"Account is {session.User.Status}.");

        // Rotate refresh & session tokens
        var newRefreshToken = crypto.GenerateOpaqueToken(48);
        var newSessionToken = crypto.GenerateOpaqueToken(48);

        session.RefreshTokenHash = crypto.HashToken(newRefreshToken);
        session.SessionTokenHash = crypto.HashToken(newSessionToken);
        session.LastUsedAt = now;
        session.IpAddress = ipAddress ?? session.IpAddress;
        session.UserAgent = userAgent ?? session.UserAgent;

        await db.SaveChangesAsync(ct);

        var accessToken = crypto.CreateAccessToken(
            session.UserId,
            session.User.Email,
            session.User.Role.ToString(),
            session.Id,
            out _,
            out var accessExpiresAt);

        logger.LogInformation("Rotated tokens for user {UserId} on session {SessionId}", session.UserId, session.Id);

        return ServiceResult<AuthTokenResponseDto>.Ok(BuildTokenResponse(
            accessToken,
            newRefreshToken,
            newSessionToken,
            accessExpiresAt,
            session.ExpiresAt,
            session.Id,
            session.User));
    }

    public async Task<ServiceResult> LogoutAsync(Guid sessionId, CancellationToken ct = default)
    {
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct);
        if (session is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, "Session not found.");

        if (!session.IsRevoked)
        {
            session.IsRevoked = true;
            session.RevokedAt = DateTimeOffset.UtcNow;
            session.RevokedReason = "UserLogout";
            await db.SaveChangesAsync(ct);
            logger.LogInformation("User {UserId} logged out of session {SessionId}", session.UserId, session.Id);
        }

        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult> LogoutAllSessionsAsync(Guid userId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var activeSessions = await db.UserSessions
            .Where(s => s.UserId == userId && !s.IsRevoked)
            .ToListAsync(ct);

        foreach (var session in activeSessions)
        {
            session.IsRevoked = true;
            session.RevokedAt = now;
            session.RevokedReason = "LogoutAll";
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Revoked {Count} active sessions for user {UserId}", activeSessions.Count, userId);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<IReadOnlyList<SessionResponseDto>>> GetActiveSessionsAsync(
        Guid userId,
        Guid currentSessionId,
        CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var sessions = await db.UserSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && !s.IsRevoked && s.ExpiresAt > now)
            .OrderByDescending(s => s.LastUsedAt)
            .Select(s => new SessionResponseDto(
                s.Id,
                s.DeviceName,
                s.IpAddress,
                s.CreatedAt,
                s.LastUsedAt,
                s.ExpiresAt,
                s.Id == currentSessionId))
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<SessionResponseDto>>.Ok(sessions);
    }

    public async Task<ServiceResult> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken ct = default)
    {
        var session = await db.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct);
        if (session is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, "Session not found.");

        session.IsRevoked = true;
        session.RevokedAt = DateTimeOffset.UtcNow;
        session.RevokedReason = "RevokedByUser";
        await db.SaveChangesAsync(ct);

        logger.LogInformation("User {UserId} revoked session {SessionId}", userId, sessionId);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<ForgotPasswordResponseDto>> ForgotPasswordAsync(
        ForgotPasswordDto dto,
        bool isDevelopment,
        CancellationToken ct = default)
    {
        const string genericMessage = "If an account with that email exists, a password reset link has been generated.";
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null)
            return ServiceResult<ForgotPasswordResponseDto>.Ok(new ForgotPasswordResponseDto(genericMessage));

        var rawToken = crypto.GenerateOpaqueToken(32);
        var now = DateTimeOffset.UtcNow;

        db.PasswordResetTokens.Add(new PasswordResetTokenModel
        {
            UserId = user.Id,
            TokenHash = crypto.HashToken(rawToken),
            ExpiresAt = now.AddMinutes(_options.PasswordResetMinutes),
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Password reset token generated for user {UserId}", user.Id);

        return ServiceResult<ForgotPasswordResponseDto>.Ok(
            new ForgotPasswordResponseDto(genericMessage, isDevelopment ? rawToken : null));
    }

    public async Task<ServiceResult> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default)
    {
        var tokenHash = crypto.HashToken(dto.Token.Trim());
        var now = DateTimeOffset.UtcNow;

        var resetToken = await db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

        if (resetToken is null || resetToken.UsedAt.HasValue || resetToken.ExpiresAt <= now)
            return ServiceResult.Fail(StatusCodes.Status400BadRequest, "Invalid or expired password reset token.");

        var user = resetToken.User;
        user.PasswordHash = crypto.HashPassword(dto.NewPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
        user.UpdatedAt = now;
        resetToken.UsedAt = now;

        // Revoke all active sessions on password reset
        var activeSessions = await db.UserSessions
            .Where(s => s.UserId == user.Id && !s.IsRevoked)
            .ToListAsync(ct);

        foreach (var session in activeSessions)
        {
            session.IsRevoked = true;
            session.RevokedAt = now;
            session.RevokedReason = "PasswordReset";
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Password reset completed for user {UserId}; {SessionCount} sessions revoked", user.Id, activeSessions.Count);

        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult> ChangePasswordAsync(
        Guid userId,
        Guid currentSessionId,
        AuthChangePasswordDto dto,
        CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, "User not found.");

        if (!crypto.VerifyPassword(dto.CurrentPassword, user.PasswordHash))
            return ServiceResult.Fail(StatusCodes.Status400BadRequest, "Current password is incorrect.");

        var now = DateTimeOffset.UtcNow;
        user.PasswordHash = crypto.HashPassword(dto.NewPassword);
        user.UpdatedAt = now;

        if (dto.RevokeOtherSessions)
        {
            var otherSessions = await db.UserSessions
                .Where(s => s.UserId == userId && s.Id != currentSessionId && !s.IsRevoked)
                .ToListAsync(ct);

            foreach (var session in otherSessions)
            {
                session.IsRevoked = true;
                session.RevokedAt = now;
                session.RevokedReason = "PasswordChanged";
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("User {UserId} changed password", userId);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<MfaSetupResponseDto>> SetupMfaAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult<MfaSetupResponseDto>.Fail(StatusCodes.Status404NotFound, "User not found.");

        if (user.MfaEnabled)
            return ServiceResult<MfaSetupResponseDto>.Fail(StatusCodes.Status409Conflict, "MFA is already enabled.");

        var secret = crypto.GenerateTotpSecret();
        user.MfaSecretEncrypted = crypto.EncryptSecret(secret);
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var uri = crypto.BuildTotpUri(user.Email, secret);
        logger.LogInformation("MFA setup initiated for user {UserId}", userId);
        return ServiceResult<MfaSetupResponseDto>.Ok(new MfaSetupResponseDto(secret, uri));
    }

    public async Task<ServiceResult<MfaEnableResponseDto>> EnableMfaAsync(Guid userId, EnableMfaDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult<MfaEnableResponseDto>.Fail(StatusCodes.Status404NotFound, "User not found.");

        if (user.MfaEnabled)
            return ServiceResult<MfaEnableResponseDto>.Fail(StatusCodes.Status409Conflict, "MFA is already enabled.");

        if (string.IsNullOrWhiteSpace(user.MfaSecretEncrypted))
            return ServiceResult<MfaEnableResponseDto>.Fail(StatusCodes.Status400BadRequest, "MFA setup must be initiated before enabling.");

        var secret = crypto.DecryptSecret(user.MfaSecretEncrypted);
        if (!crypto.VerifyTotpCode(secret, dto.Code))
            return ServiceResult<MfaEnableResponseDto>.Fail(StatusCodes.Status400BadRequest, "Invalid TOTP verification code.");

        var now = DateTimeOffset.UtcNow;
        user.MfaEnabled = true;
        user.UpdatedAt = now;

        var existingCodes = await db.MfaRecoveryCodes.Where(r => r.UserId == userId).ToListAsync(ct);
        db.MfaRecoveryCodes.RemoveRange(existingCodes);

        var plaintextCodes = crypto.GenerateRecoveryCodes(8);
        foreach (var code in plaintextCodes)
        {
            db.MfaRecoveryCodes.Add(new MfaRecoveryCodeModel
            {
                UserId = userId,
                CodeHash = crypto.HashToken(code.ToUpperInvariant()),
                CreatedAt = now
            });
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("MFA enabled for user {UserId}", userId);
        return ServiceResult<MfaEnableResponseDto>.Ok(new MfaEnableResponseDto(true, plaintextCodes));
    }

    public async Task<ServiceResult> DisableMfaAsync(Guid userId, DisableMfaDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, "User not found.");

        if (!user.MfaEnabled)
            return ServiceResult.Fail(StatusCodes.Status400BadRequest, "MFA is not enabled.");

        if (!crypto.VerifyPassword(dto.Password, user.PasswordHash))
            return ServiceResult.Fail(StatusCodes.Status400BadRequest, "Password is incorrect.");

        if (!string.IsNullOrWhiteSpace(dto.Code) && !string.IsNullOrWhiteSpace(user.MfaSecretEncrypted))
        {
            var secret = crypto.DecryptSecret(user.MfaSecretEncrypted);
            if (!crypto.VerifyTotpCode(secret, dto.Code))
                return ServiceResult.Fail(StatusCodes.Status400BadRequest, "Invalid TOTP verification code.");
        }

        user.MfaEnabled = false;
        user.MfaSecretEncrypted = null;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        var recoveryCodes = await db.MfaRecoveryCodes.Where(r => r.UserId == userId).ToListAsync(ct);
        db.MfaRecoveryCodes.RemoveRange(recoveryCodes);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("MFA disabled for user {UserId}", userId);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<AuthUserSummaryDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult<AuthUserSummaryDto>.Fail(StatusCodes.Status404NotFound, "User not found.");

        return ServiceResult<AuthUserSummaryDto>.Ok(ToSummary(user));
    }

    private async Task<AuthTokenResponseDto> CreateSessionAndTokensAsync(
        UserModal user,
        string? deviceName,
        string? ipAddress,
        string? userAgent,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var refreshToken = crypto.GenerateOpaqueToken(48);
        var sessionToken = crypto.GenerateOpaqueToken(48);
        var refreshExpiresAt = now.AddDays(_options.RefreshTokenDays);

        var session = new UserSessionModel
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionTokenHash = crypto.HashToken(sessionToken),
            RefreshTokenHash = crypto.HashToken(refreshToken),
            TokenFamilyId = Guid.NewGuid(),
            DeviceName = string.IsNullOrWhiteSpace(deviceName) ? null : deviceName.Trim(),
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = now,
            LastUsedAt = now,
            ExpiresAt = refreshExpiresAt
        };

        db.UserSessions.Add(session);
        await db.SaveChangesAsync(ct);

        var accessToken = crypto.CreateAccessToken(
            user.Id,
            user.Email,
            user.Role.ToString(),
            session.Id,
            out _,
            out var accessExpiresAt);

        return BuildTokenResponse(accessToken, refreshToken, sessionToken, accessExpiresAt, refreshExpiresAt, session.Id, user);
    }

    private async Task RevokeTokenFamilyAsync(Guid tokenFamilyId, string reason, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var familySessions = await db.UserSessions
            .Where(s => s.TokenFamilyId == tokenFamilyId && !s.IsRevoked)
            .ToListAsync(ct);

        foreach (var s in familySessions)
        {
            s.IsRevoked = true;
            s.RevokedAt = now;
            s.RevokedReason = reason;
        }

        await db.SaveChangesAsync(ct);
    }

    private AuthTokenResponseDto BuildTokenResponse(
        string accessToken,
        string refreshToken,
        string sessionToken,
        DateTimeOffset accessExpiresAt,
        DateTimeOffset refreshExpiresAt,
        Guid sessionId,
        UserModal user) =>
        new(
            accessToken,
            refreshToken,
            sessionToken,
            "Bearer",
            crypto.ActiveSigningAlgorithm,
            accessExpiresAt,
            refreshExpiresAt,
            sessionId,
            ToSummary(user));

    private static AuthUserSummaryDto ToSummary(UserModal user) =>
        new(user.Id, user.FullName, user.Email, user.PortfolioName, user.Role, user.Status, user.MfaEnabled);
}
