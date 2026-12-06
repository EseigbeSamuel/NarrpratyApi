using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace NarrpratyApi.Modules.Auth;

public record AccessTokenClaims(
    Guid UserId,
    string Email,
    string Role,
    Guid SessionId,
    string TokenId,
    DateTimeOffset ExpiresAt
);

public interface IAuthCryptoService
{
    string ActiveSigningAlgorithm { get; }
    string HashPassword(string password);
    bool VerifyPassword(string password, string storedHash);
    string GenerateOpaqueToken(int byteLength = 48);
    string HashToken(string rawToken);
    string EncryptSecret(string plaintext);
    string DecryptSecret(string encryptedPayload);
    string CreateAccessToken(Guid userId, string email, string role, Guid sessionId, out string tokenId, out DateTimeOffset expiresAt);
    AccessTokenClaims? ValidateAccessToken(string token);
    string GenerateTotpSecret();
    string BuildTotpUri(string email, string secret, string issuer = "Narrpraty");
    bool VerifyTotpCode(string secret, string code);
    List<string> GenerateRecoveryCodes(int count = 8);
}

public sealed class AuthCryptoService : IAuthCryptoService, IDisposable
{
    private const int SaltSize = 16;
    private const int Pbkdf2KeySize = 64;
    private const int Pbkdf2Iterations = 210_000;
    private const int AesNonceSize = 12;
    private const int AesTagSize = 16;

    private readonly AuthOptions _options;
    private readonly byte[] _aesKey;
    private readonly byte[] _hmacKey;
    private readonly MLDsa? _mlDsaKey;

    public string ActiveSigningAlgorithm { get; }

    public AuthCryptoService(IOptions<AuthOptions> options, ILogger<AuthCryptoService> logger)
    {
        _options = options.Value;
        var masterBytes = Encoding.UTF8.GetBytes(_options.MasterSecret);
        _aesKey = SHA256.HashData(masterBytes);
        _hmacKey = SHA512.HashData(masterBytes);

        if (MLDsa.IsSupported)
        {
            if (!string.IsNullOrWhiteSpace(_options.MlDsaPrivateKeyBase64))
            {
                var pkcs8 = Convert.FromBase64String(_options.MlDsaPrivateKeyBase64);
                _mlDsaKey = MLDsa.ImportPkcs8PrivateKey(pkcs8);
            }
            else
            {
                _mlDsaKey = MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65);
                logger.LogWarning(
                    "Auth:MlDsaPrivateKeyBase64 is not configured; generated an ephemeral ML-DSA-65 keypair for this process.");
            }

            ActiveSigningAlgorithm = "ML-DSA-65";
            logger.LogInformation("Post-quantum token signing initialized with {Algorithm} (NIST FIPS 204).", ActiveSigningAlgorithm);
        }
        else
        {
            ActiveSigningAlgorithm = "HS512";
            logger.LogWarning(
                "ML-DSA is not supported on this OS/OpenSSL build; falling back to quantum-resistant {Algorithm} (512-bit HMAC).",
                ActiveSigningAlgorithm);
        }
    }

    public string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA512, Pbkdf2KeySize);
        return $"v2.pbkdf2-sha512.{Pbkdf2Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length == 5 && parts[0] == "v2" && int.TryParse(parts[2], out var iterations))
        {
            try
            {
                var salt = Convert.FromBase64String(parts[3]);
                var expectedHash = Convert.FromBase64String(parts[4]);
                var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA512, expectedHash.Length);
                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Backward compatibility with v1 PBKDF2-SHA256 hashes from UserService
        if (parts.Length == 2)
        {
            try
            {
                var salt = Convert.FromBase64String(parts[0]);
                var expectedHash = Convert.FromBase64String(parts[1]);
                var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expectedHash.Length);
                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        return false;
    }

    public string GenerateOpaqueToken(int byteLength = 48) =>
        Base64UrlEncode(RandomNumberGenerator.GetBytes(byteLength));

    public string HashToken(string rawToken)
    {
        var hash = SHA512.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash);
    }

    public string EncryptSecret(string plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(AesNonceSize);
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[AesTagSize];

        using var aes = new AesGcm(_aesKey, AesTagSize);
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        return $"{Convert.ToBase64String(nonce)}.{Convert.ToBase64String(tag)}.{Convert.ToBase64String(ciphertext)}";
    }

    public string DecryptSecret(string encryptedPayload)
    {
        var parts = encryptedPayload.Split('.');
        if (parts.Length != 3)
            throw new CryptographicException("Invalid encrypted secret format.");

        var nonce = Convert.FromBase64String(parts[0]);
        var tag = Convert.FromBase64String(parts[1]);
        var ciphertext = Convert.FromBase64String(parts[2]);
        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(_aesKey, AesTagSize);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }

    public string CreateAccessToken(Guid userId, string email, string role, Guid sessionId, out string tokenId, out DateTimeOffset expiresAt)
    {
        var now = DateTimeOffset.UtcNow;
        expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        tokenId = Guid.NewGuid().ToString("N");

        var headerJson = JsonSerializer.Serialize(new { alg = ActiveSigningAlgorithm, typ = "JWT" });
        var payloadJson = JsonSerializer.Serialize(new
        {
            sub = userId.ToString(),
            email,
            role,
            sid = sessionId.ToString(),
            jti = tokenId,
            iss = _options.Issuer,
            aud = _options.Audience,
            iat = now.ToUnixTimeSeconds(),
            exp = expiresAt.ToUnixTimeSeconds()
        });

        var signingInput = $"{Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson))}.{Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson))}";
        var signingInputBytes = Encoding.UTF8.GetBytes(signingInput);

        byte[] signatureBytes;
        if (_mlDsaKey is not null)
        {
            signatureBytes = _mlDsaKey.SignData(signingInputBytes);
        }
        else
        {
            signatureBytes = HMACSHA512.HashData(_hmacKey, signingInputBytes);
        }

        return $"{signingInput}.{Base64UrlEncode(signatureBytes)}";
    }

    public AccessTokenClaims? ValidateAccessToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var parts = token.Split('.');
        if (parts.Length != 3)
            return null;

        try
        {
            var headerBytes = Base64UrlDecode(parts[0]);
            var payloadBytes = Base64UrlDecode(parts[1]);
            var signatureBytes = Base64UrlDecode(parts[2]);
            var signingInputBytes = Encoding.UTF8.GetBytes($"{parts[0]}.{parts[1]}");

            using var headerDoc = JsonDocument.Parse(headerBytes);
            var alg = headerDoc.RootElement.TryGetProperty("alg", out var algEl) ? algEl.GetString() : null;

            bool signatureValid;
            if (alg == "ML-DSA-65" && _mlDsaKey is not null)
            {
                signatureValid = _mlDsaKey.VerifyData(signingInputBytes, signatureBytes);
            }
            else if (alg == "HS512")
            {
                var expected = HMACSHA512.HashData(_hmacKey, signingInputBytes);
                signatureValid = CryptographicOperations.FixedTimeEquals(signatureBytes, expected);
            }
            else
            {
                return null;
            }

            if (!signatureValid)
                return null;

            using var payloadDoc = JsonDocument.Parse(payloadBytes);
            var root = payloadDoc.RootElement;

            var iss = root.GetProperty("iss").GetString();
            var aud = root.GetProperty("aud").GetString();
            if (iss != _options.Issuer || aud != _options.Audience)
                return null;

            var expUnix = root.GetProperty("exp").GetInt64();
            var expiresAt = DateTimeOffset.FromUnixTimeSeconds(expUnix);
            if (expiresAt <= DateTimeOffset.UtcNow)
                return null;

            var userId = Guid.Parse(root.GetProperty("sub").GetString()!);
            var email = root.GetProperty("email").GetString()!;
            var role = root.GetProperty("role").GetString()!;
            var sessionId = Guid.Parse(root.GetProperty("sid").GetString()!);
            var jti = root.GetProperty("jti").GetString()!;

            return new AccessTokenClaims(userId, email, role, sessionId, jti, expiresAt);
        }
        catch
        {
            return null;
        }
    }

    public string GenerateTotpSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        return Base32Encode(bytes);
    }

    public string BuildTotpUri(string email, string secret, string issuer = "Narrpraty") =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(email)}?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period=30";

    public bool VerifyTotpCode(string secret, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var cleanCode = code.Trim();
        if (cleanCode.Length != 6 || !cleanCode.All(char.IsDigit))
            return false;

        var secretBytes = Base32Decode(secret);
        var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

        for (long offset = -1; offset <= 1; offset++)
        {
            var expected = ComputeTotp(secretBytes, currentStep + offset);
            if (CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(cleanCode)))
            {
                return true;
            }
        }

        return false;
    }

    public List<string> GenerateRecoveryCodes(int count = 8)
    {
        var codes = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var bytes = RandomNumberGenerator.GetBytes(5);
            var hex = Convert.ToHexString(bytes);
            codes.Add($"{hex[..5]}-{hex[5..]}");
        }
        return codes;
    }

    private static string ComputeTotp(byte[] secret, long timestep)
    {
        var counterBytes = BitConverter.GetBytes(timestep);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        var hash = HMACSHA1.HashData(secret, counterBytes);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24)
                   | ((hash[offset + 1] & 0xFF) << 16)
                   | ((hash[offset + 2] & 0xFF) << 8)
                   | (hash[offset + 3] & 0xFF);

        var otp = binary % 1_000_000;
        return otp.ToString("D6");
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }

    private static string Base32Encode(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;

        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                result.Append(alphabet[(buffer >> bitsLeft) & 0x1F]);
            }
        }

        if (bitsLeft > 0)
            result.Append(alphabet[(buffer << (5 - bitsLeft)) & 0x1F]);

        return result.ToString();
    }

    private static byte[] Base32Decode(string base32)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var cleaned = base32.Trim().Replace("=", "").ToUpperInvariant();
        var output = new List<byte>(cleaned.Length * 5 / 8);
        int buffer = 0, bitsLeft = 0;

        foreach (var c in cleaned)
        {
            var val = alphabet.IndexOf(c);
            if (val < 0)
                throw new FormatException("Invalid Base32 character.");

            buffer = (buffer << 5) | val;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                output.Add((byte)((buffer >> bitsLeft) & 0xFF));
            }
        }

        return [.. output];
    }

    public void Dispose()
    {
        _mlDsaKey?.Dispose();
    }
}
