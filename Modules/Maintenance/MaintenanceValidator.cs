namespace NarrpratyApi.Modules.Maintenance;

public class MaintenanceValidator
{
    public Dictionary<string, string[]> ValidateCreate(CreateMaintenanceTicketDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.PropertyId == Guid.Empty)
            AddError(errors, "PropertyId", "PropertyId is required.");

        ValidateRequiredLength(dto.Title, "Title", 2, 200, errors);
        ValidateRequiredLength(dto.Description, "Description", 2, 2000, errors);

        if (dto.EstimatedCost < 0)
            AddError(errors, "EstimatedCost", "EstimatedCost cannot be negative.");

        if (!Enum.IsDefined(dto.Category))
            AddError(errors, "Category", "Invalid maintenance category.");

        if (!Enum.IsDefined(dto.Priority))
            AddError(errors, "Priority", "Invalid maintenance priority.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdate(UpdateMaintenanceTicketDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.PropertyId == Guid.Empty)
            AddError(errors, "PropertyId", "PropertyId is required.");

        ValidateRequiredLength(dto.Title, "Title", 2, 200, errors);
        ValidateRequiredLength(dto.Description, "Description", 2, 2000, errors);

        if (dto.EstimatedCost < 0)
            AddError(errors, "EstimatedCost", "EstimatedCost cannot be negative.");

        if (dto.ActualCost is < 0)
            AddError(errors, "ActualCost", "ActualCost cannot be negative.");

        if (!Enum.IsDefined(dto.Category))
            AddError(errors, "Category", "Invalid maintenance category.");

        if (!Enum.IsDefined(dto.Priority))
            AddError(errors, "Priority", "Invalid maintenance priority.");

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid maintenance status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePatch(PatchMaintenanceTicketDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.Title is not null)
            ValidateRequiredLength(dto.Title, "Title", 2, 200, errors);

        if (dto.Description is not null)
            ValidateRequiredLength(dto.Description, "Description", 2, 2000, errors);

        if (dto.EstimatedCost is < 0)
            AddError(errors, "EstimatedCost", "EstimatedCost cannot be negative.");

        if (dto.ActualCost is < 0)
            AddError(errors, "ActualCost", "ActualCost cannot be negative.");

        if (dto.Category.HasValue && !Enum.IsDefined(dto.Category.Value))
            AddError(errors, "Category", "Invalid maintenance category.");

        if (dto.Priority.HasValue && !Enum.IsDefined(dto.Priority.Value))
            AddError(errors, "Priority", "Invalid maintenance priority.");

        if (dto.Status.HasValue && !Enum.IsDefined(dto.Status.Value))
            AddError(errors, "Status", "Invalid maintenance status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateComment(CreateMaintenanceCommentDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        ValidateRequiredLength(dto.AuthorName, "AuthorName", 2, 150, errors);
        ValidateRequiredLength(dto.Comment, "Comment", 1, 2000, errors);
        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateQuery(MaintenanceQueryDto query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (query.Page < 1)
            AddError(errors, "Page", "Page must be at least 1.");

        if (query.PageSize is < 1 or > 100)
            AddError(errors, "PageSize", "PageSize must be between 1 and 100.");

        if (query.Category.HasValue && !Enum.IsDefined(query.Category.Value))
            AddError(errors, "Category", "Invalid maintenance category.");

        if (query.Priority.HasValue && !Enum.IsDefined(query.Priority.Value))
            AddError(errors, "Priority", "Invalid maintenance priority.");

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
            AddError(errors, "Status", "Invalid maintenance status.");

        return ToResult(errors);
    }

    private static void ValidateRequiredLength(string? value, string fieldName, int minLength, int maxLength, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            AddError(errors, fieldName, $"{fieldName} is required.");
            return;
        }

        var trimmed = value.Trim();
        if (trimmed.Length < minLength)
            AddError(errors, fieldName, $"{fieldName} must be at least {minLength} characters.");
        if (trimmed.Length > maxLength)
            AddError(errors, fieldName, $"{fieldName} must not exceed {maxLength} characters.");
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
