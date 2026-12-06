using System.Net.Mail;

namespace NarrpratyApi.Modules.Auth;

public class AuthValidator
{
    public Dictionary<string, string[]> ValidateRegister(RegisterDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length < 2)
            AddError(errors, "FullName", "Full name must be at least 2 characters.");
        else if (dto.FullName.Trim().Length > 150)
            AddError(errors, "FullName", "Full name must not exceed 150 characters.");

        ValidateEmail(dto.Email, errors);
        ValidateStrongPassword(dto.Password, "Password", errors);

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateLogin(LoginDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        ValidateEmail(dto.Email, errors);

        if (string.IsNullOrWhiteSpace(dto.Password))
            AddError(errors, "Password", "Password is required.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateMfaChallenge(MfaChallengeVerifyDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(dto.MfaChallengeToken))
            AddError(errors, "MfaChallengeToken", "MFA challenge token is required.");

        if (string.IsNullOrWhiteSpace(dto.Code) && string.IsNullOrWhiteSpace(dto.RecoveryCode))
            AddError(errors, "Code", "Either a 6-digit TOTP code or a recovery code is required.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateRefresh(RefreshTokenDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(dto.RefreshToken))
            AddError(errors, "RefreshToken", "Refresh token is required.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateForgotPassword(ForgotPasswordDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        ValidateEmail(dto.Email, errors);
        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateResetPassword(ResetPasswordDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(dto.Token))
            AddError(errors, "Token", "Reset token is required.");

        ValidateStrongPassword(dto.NewPassword, "NewPassword", errors);
        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateChangePassword(AuthChangePasswordDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(dto.CurrentPassword))
            AddError(errors, "CurrentPassword", "Current password is required.");

        ValidateStrongPassword(dto.NewPassword, "NewPassword", errors);

        if (!string.IsNullOrEmpty(dto.CurrentPassword) && dto.CurrentPassword == dto.NewPassword)
            AddError(errors, "NewPassword", "New password must be different from current password.");

        return ToResult(errors);
    }

    private static void ValidateEmail(string? email, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            AddError(errors, "Email", "Email is required.");
            return;
        }

        var trimmed = email.Trim();
        if (trimmed.Length > 256 || !MailAddress.TryCreate(trimmed, out var parsed) || parsed.Address != trimmed)
            AddError(errors, "Email", "Email format is invalid.");
    }

    private static void ValidateStrongPassword(string? password, string fieldName, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            AddError(errors, fieldName, $"{fieldName} is required.");
            return;
        }

        if (password.Length < 8)
            AddError(errors, fieldName, $"{fieldName} must be at least 8 characters.");
        if (password.Length > 128)
            AddError(errors, fieldName, $"{fieldName} must not exceed 128 characters.");
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var list))
        {
            list = [];
            errors[key] = list;
        }
        list.Add(message);
    }

    private static Dictionary<string, string[]> ToResult(Dictionary<string, List<string>> errors) =>
        errors.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
}
