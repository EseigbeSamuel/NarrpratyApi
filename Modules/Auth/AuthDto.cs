using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Modules.Auth;

public record RegisterDto(
    string FullName,
    string Email,
    string Password,
    string? PortfolioName = null,
    string? PhoneNumber = null,
    string? DeviceName = null
);

public record LoginDto(
    string Email,
    string Password,
    string? DeviceName = null
);

public record MfaChallengeVerifyDto(
    string MfaChallengeToken,
    string? Code = null,
    string? RecoveryCode = null,
    string? DeviceName = null
);

public record RefreshTokenDto(
    string RefreshToken,
    string? SessionToken = null
);

public record ForgotPasswordDto(string Email);

public record ResetPasswordDto(
    string Token,
    string NewPassword
);

public record AuthChangePasswordDto(
    string CurrentPassword,
    string NewPassword,
    bool RevokeOtherSessions = true
);

public record EnableMfaDto(string Code);

public record DisableMfaDto(string Password, string? Code = null);

public record AuthTokenResponseDto(
    string AccessToken,
    string RefreshToken,
    string SessionToken,
    string TokenType,
    string SigningAlgorithm,
    DateTimeOffset AccessTokenExpiresAt,
    DateTimeOffset RefreshTokenExpiresAt,
    Guid SessionId,
    AuthUserSummaryDto User
);

public record LoginResponseDto(
    bool RequiresMfa,
    string? MfaChallengeToken,
    DateTimeOffset? MfaChallengeExpiresAt,
    AuthTokenResponseDto? Tokens
);

public record AuthUserSummaryDto(
    Guid Id,
    string FullName,
    string Email,
    string? PortfolioName,
    UserRole Role,
    UserStatus Status,
    bool MfaEnabled
);

public record MfaSetupResponseDto(
    string Secret,
    string OtpAuthUri
);

public record MfaEnableResponseDto(
    bool MfaEnabled,
    IReadOnlyList<string> RecoveryCodes
);

public record SessionResponseDto(
    Guid Id,
    string? DeviceName,
    string? IpAddress,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastUsedAt,
    DateTimeOffset ExpiresAt,
    bool IsCurrent
);

public record ForgotPasswordResponseDto(
    string Message,
    string? DevResetToken = null
);
