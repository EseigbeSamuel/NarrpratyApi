namespace NarrpratyApi.Modules.Notifications;

public class NotificationValidator
{
    public Dictionary<string, string[]> ValidateCreate(CreateNotificationDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.UserId == Guid.Empty)
            AddError(errors, "UserId", "UserId is required.");

        ValidateCommonFields(dto.Title, dto.Message, dto.Category, dto.Severity, dto.TargetSection, errors);
        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateBroadcast(BroadcastNotificationDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.UserIds is null || dto.UserIds.Count == 0)
            AddError(errors, "UserIds", "At least one UserId is required.");
        else if (dto.UserIds.Any(id => id == Guid.Empty))
            AddError(errors, "UserIds", "UserIds cannot contain empty GUIDs.");

        ValidateCommonFields(dto.Title, dto.Message, dto.Category, dto.Severity, dto.TargetSection, errors);
        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdate(UpdateNotificationDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        ValidateCommonFields(dto.Title, dto.Message, dto.Category, dto.Severity, dto.TargetSection, errors);
        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateQuery(NotificationQueryDto query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (query.Page < 1)
            AddError(errors, "Page", "Page must be at least 1.");

        if (query.PageSize is < 1 or > 100)
            AddError(errors, "PageSize", "PageSize must be between 1 and 100.");

        if (query.Category.HasValue && !Enum.IsDefined(query.Category.Value))
            AddError(errors, "Category", "Invalid notification category.");

        if (query.Severity.HasValue && !Enum.IsDefined(query.Severity.Value))
            AddError(errors, "Severity", "Invalid notification severity.");

        return ToResult(errors);
    }

    private static void ValidateCommonFields(
        string? title,
        string? message,
        NotificationCategory category,
        NotificationSeverity severity,
        string? targetSection,
        Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(title))
            AddError(errors, "Title", "Title is required.");
        else if (title.Trim().Length > 160)
            AddError(errors, "Title", "Title must not exceed 160 characters.");

        if (string.IsNullOrWhiteSpace(message))
            AddError(errors, "Message", "Message is required.");
        else if (message.Trim().Length > 1000)
            AddError(errors, "Message", "Message must not exceed 1000 characters.");

        if (!Enum.IsDefined(category))
            AddError(errors, "Category", "Invalid notification category.");

        if (!Enum.IsDefined(severity))
            AddError(errors, "Severity", "Invalid notification severity.");

        if (!string.IsNullOrWhiteSpace(targetSection) && targetSection.Trim().Length > 80)
            AddError(errors, "TargetSection", "TargetSection must not exceed 80 characters.");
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
