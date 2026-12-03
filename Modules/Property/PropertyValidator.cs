namespace NarrpratyApi.Modules.Property;

public class PropertyValidator
{
    public Dictionary<string, string[]> ValidateCreate(CreatePropertyDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateRequiredLength(dto.Name, "Name", 2, 150, errors);
        ValidateRequiredLength(dto.Address, "Address", 3, 250, errors);
        ValidateRequiredLength(dto.CityStateZip, "CityStateZip", 2, 120, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 2000, errors);

        if (!Enum.IsDefined(dto.Type))
            AddError(errors, "Type", "Invalid property type.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdate(UpdatePropertyDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateRequiredLength(dto.Name, "Name", 2, 150, errors);
        ValidateRequiredLength(dto.Address, "Address", 3, 250, errors);
        ValidateRequiredLength(dto.CityStateZip, "CityStateZip", 2, 120, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 2000, errors);

        if (!Enum.IsDefined(dto.Type))
            AddError(errors, "Type", "Invalid property type.");

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid property status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePatch(PatchPropertyDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.Name is not null)
            ValidateRequiredLength(dto.Name, "Name", 2, 150, errors);

        if (dto.Address is not null)
            ValidateRequiredLength(dto.Address, "Address", 3, 250, errors);

        if (dto.CityStateZip is not null)
            ValidateRequiredLength(dto.CityStateZip, "CityStateZip", 2, 120, errors);

        ValidateOptionalLength(dto.Notes, "Notes", 2000, errors);

        if (dto.Type.HasValue && !Enum.IsDefined(dto.Type.Value))
            AddError(errors, "Type", "Invalid property type.");

        if (dto.Status.HasValue && !Enum.IsDefined(dto.Status.Value))
            AddError(errors, "Status", "Invalid property status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateCreateUnit(CreatePropertyUnitDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateRequiredLength(dto.UnitNumber, "UnitNumber", 1, 50, errors);
        ValidateUnitMetrics(dto.Bedrooms, dto.Bathrooms, dto.SquareFeet, dto.MonthlyRent, errors);

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid unit status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdateUnit(UpdatePropertyUnitDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        ValidateRequiredLength(dto.UnitNumber, "UnitNumber", 1, 50, errors);
        ValidateUnitMetrics(dto.Bedrooms, dto.Bathrooms, dto.SquareFeet, dto.MonthlyRent, errors);

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid unit status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePatchUnit(PatchPropertyUnitDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.UnitNumber is not null)
            ValidateRequiredLength(dto.UnitNumber, "UnitNumber", 1, 50, errors);

        if (dto.Bedrooms is < 0 or > 50)
            AddError(errors, "Bedrooms", "Bedrooms must be between 0 and 50.");

        if (dto.Bathrooms is < 0 or > 50)
            AddError(errors, "Bathrooms", "Bathrooms must be between 0 and 50.");

        if (dto.SquareFeet is < 0 or > 1_000_000)
            AddError(errors, "SquareFeet", "SquareFeet must be between 0 and 1,000,000.");

        if (dto.MonthlyRent is < 0)
            AddError(errors, "MonthlyRent", "MonthlyRent cannot be negative.");

        if (dto.Status.HasValue && !Enum.IsDefined(dto.Status.Value))
            AddError(errors, "Status", "Invalid unit status.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateQuery(PropertyQueryDto query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (query.Page < 1)
            AddError(errors, "Page", "Page must be at least 1.");

        if (query.PageSize is < 1 or > 100)
            AddError(errors, "PageSize", "PageSize must be between 1 and 100.");

        if (query.Type.HasValue && !Enum.IsDefined(query.Type.Value))
            AddError(errors, "Type", "Invalid property type.");

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
            AddError(errors, "Status", "Invalid property status.");

        return ToResult(errors);
    }

    private static void ValidateUnitMetrics(
        int bedrooms,
        double bathrooms,
        int squareFeet,
        decimal monthlyRent,
        Dictionary<string, List<string>> errors)
    {
        if (bedrooms is < 0 or > 50)
            AddError(errors, "Bedrooms", "Bedrooms must be between 0 and 50.");

        if (bathrooms is < 0 or > 50)
            AddError(errors, "Bathrooms", "Bathrooms must be between 0 and 50.");

        if (squareFeet is < 0 or > 1_000_000)
            AddError(errors, "SquareFeet", "SquareFeet must be between 0 and 1,000,000.");

        if (monthlyRent < 0)
            AddError(errors, "MonthlyRent", "MonthlyRent cannot be negative.");
    }

    private static void ValidateRequiredLength(
        string? value,
        string fieldName,
        int minLength,
        int maxLength,
        Dictionary<string, List<string>> errors)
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

    private static void ValidateOptionalLength(
        string? value,
        string fieldName,
        int maxLength,
        Dictionary<string, List<string>> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maxLength)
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
