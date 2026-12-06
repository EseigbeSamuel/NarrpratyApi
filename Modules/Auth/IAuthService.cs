using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Auth;

public interface IAuthService
{
    Task<ServiceResult<AuthTokenResponseDto>> RegisterAsync(RegisterDto dto, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task<ServiceResult<LoginResponseDto>> LoginAsync(LoginDto dto, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task<ServiceResult<AuthTokenResponseDto>> VerifyMfaChallengeAsync(MfaChallengeVerifyDto dto, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task<ServiceResult<AuthTokenResponseDto>> RefreshTokenAsync(RefreshTokenDto dto, string? ipAddress, string? userAgent, CancellationToken ct = default);
    Task<ServiceResult> LogoutAsync(Guid sessionId, CancellationToken ct = default);
    Task<ServiceResult> LogoutAllSessionsAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<SessionResponseDto>>> GetActiveSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken ct = default);
    Task<ServiceResult> RevokeSessionAsync(Guid userId, Guid sessionId, CancellationToken ct = default);
    Task<ServiceResult<ForgotPasswordResponseDto>> ForgotPasswordAsync(ForgotPasswordDto dto, bool isDevelopment, CancellationToken ct = default);
    Task<ServiceResult> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken ct = default);
    Task<ServiceResult> ChangePasswordAsync(Guid userId, Guid currentSessionId, AuthChangePasswordDto dto, CancellationToken ct = default);
    Task<ServiceResult<MfaSetupResponseDto>> SetupMfaAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<MfaEnableResponseDto>> EnableMfaAsync(Guid userId, EnableMfaDto dto, CancellationToken ct = default);
    Task<ServiceResult> DisableMfaAsync(Guid userId, DisableMfaDto dto, CancellationToken ct = default);
    Task<ServiceResult<AuthUserSummaryDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}
