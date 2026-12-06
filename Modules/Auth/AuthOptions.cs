namespace NarrpratyApi.Modules.Auth;

public class AuthOptions
{
    public const string SectionName = "Auth";

    public string Issuer { get; set; } = "NarrpratyApi";
    public string Audience { get; set; } = "NarrpratyClient";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
    public int SessionIdleTimeoutDays { get; set; } = 14;
    public int MfaChallengeMinutes { get; set; } = 5;
    public int PasswordResetMinutes { get; set; } = 15;
    public int MaxFailedLoginAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>
    /// Base64-encoded secret used for HMAC-SHA512 fallback signing and AES-256-GCM key derivation.
    /// In production, supply a 32+ byte secret via environment variables or user secrets.
    /// </summary>
    public string MasterSecret { get; set; } = "DEV-ONLY-CHANGE-ME-NARRPRATY-POST-QUANTUM-MASTER-SECRET-2026!";

    /// <summary>
    /// Optional Base64-encoded PKCS#8 private key for ML-DSA-65 (NIST FIPS 204).
    /// When omitted, an ephemeral ML-DSA-65 keypair is generated at startup if supported by the OS.
    /// </summary>
    public string? MlDsaPrivateKeyBase64 { get; set; }
}
