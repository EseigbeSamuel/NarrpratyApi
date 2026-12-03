using System.Net.Mail;

namespace NarrpratyApi.Modules.User;

public class UserValidator
{
    public Dictionary<string, string[]> ValidateCreate(CreateUserDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateFullName(dto.FullName, required: true, errors);
        ValidateEmail(dto.Email, required: true, errors);
        ValidatePassword(dto.Password, "Password", errors);
        ValidateOptionalLength(dto.PhoneNumber, "PhoneNumber", 32, errors);
        ValidateOptionalLength(dto.PortfolioName, "PortfolioName", 150, errors);
        ValidateAvatarUrl(dto.AvatarUrl, errors);

        if (!Enum.IsDefined(dto.Role))
            AddError(errors, "Role", "Invalid user role.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdate(UpdateUserDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateFullName(dto.FullName, required: true, errors);
        ValidateEmail(dto.Email, required: true, errors);
        ValidateOptionalLength(dto.PhoneNumber, "PhoneNumber", 32, errors);
        ValidateOptionalLength(dto.PortfolioName, "PortfolioName", 150, errors);
        ValidateAvatarUrl(dto.AvatarUrl, errors);

        if (!Enum.IsDefined(dto.Role))
            AddError(errors, "Role", "Invalid user role.");

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid user status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePatch(PatchUserDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.FullName is not null)
            ValidateFullName(dto.FullName, required: true, errors);

        if (dto.Email is not null)
            ValidateEmail(dto.Email, required: true, errors);

        ValidateOptionalLength(dto.PhoneNumber, "PhoneNumber", 32, errors);
        ValidateOptionalLength(dto.PortfolioName, "PortfolioName", 150, errors);
        ValidateAvatarUrl(dto.AvatarUrl, errors);

        if (dto.Role.HasValue && !Enum.IsDefined(dto.Role.Value))
            AddError(errors, "Role", "Invalid user role.");

        if (dto.Status.HasValue && !Enum.IsDefined(dto.Status.Value))
            AddError(errors, "Status", "Invalid user status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateChangePassword(ChangePasswordDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(dto.CurrentPassword))
            AddError(errors, "CurrentPassword", "Current password is required.");

        ValidatePassword(dto.NewPassword, "NewPassword", errors);

        if (!string.IsNullOrEmpty(dto.CurrentPassword) && dto.CurrentPassword == dto.NewPassword)
            AddError(errors, "NewPassword", "New password must be different from current password.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateQuery(UserQueryDto query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (query.Page < 1)
            AddError(errors, "Page", "Page must be at least 1.");

        if (query.PageSize is < 1 or > 100)
            AddError(errors, "PageSize", "PageSize must be between 1 and 100.");

        if (query.Role.HasValue && !Enum.IsDefined(query.Role.Value))
            AddError(errors, "Role", "Invalid user role.");

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
            AddError(errors, "Status", "Invalid user status.");

        return ToResult(errors);
    }

    private static void ValidateFullName(string? fullName, bool required, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            if (required)
                AddError(errors, "FullName", "Full name is required.");
            return;
        }

        var trimmed = fullName.Trim();
        if (trimmed.Length < 2)
            AddError(errors, "FullName", "Full name must be at least 2 characters.");
        if (trimmed.Length > 150)
            AddError(errors, "FullName", "Full name must not exceed 150 characters.");
    }

    private static void ValidateEmail(string? email, bool required, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            if (required)
                AddError(errors, "Email", "Email is required.");
            return;
        }

        var trimmed = email.Trim();
        if (trimmed.Length > 256)
            AddError(errors, "Email", "Email must not exceed 256 characters.");

        if (!MailAddress.TryCreate(trimmed, out var parsed) || parsed.Address != trimmed)
            AddError(errors, "Email", "Email format is invalid.");
    }

    private static void ValidatePassword(string? password, string fieldName, Dictionary<string, List<string>> errors)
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

    private static void ValidateOptionalLength(string? value, string fieldName, int maxLength, Dictionary<string, List<string>> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maxLength)
            AddError(errors, fieldName, $"{fieldName} must not exceed {maxLength} characters.");
    }

    private static void ValidateAvatarUrl(string? avatarUrl, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl))
            return;

        var trimmed = avatarUrl.Trim();
        if (trimmed.Length > 500)
            AddError(errors, "AvatarUrl", "AvatarUrl must not exceed 500 characters.");

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            AddError(errors, "AvatarUrl", "AvatarUrl must be a valid HTTP or HTTPS URL.");
        }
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
