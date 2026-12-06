namespace NarrpratyApi.Modules.Finance;

public class FinanceValidator
{
    public Dictionary<string, string[]> ValidateCreatePayment(CreateRentPaymentDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.PropertyId == Guid.Empty)
            AddError(errors, "PropertyId", "PropertyId is required.");

        if (dto.UnitId == Guid.Empty)
            AddError(errors, "UnitId", "UnitId is required.");

        if (dto.Amount <= 0)
            AddError(errors, "Amount", "Amount must be greater than 0.");

        ValidateRequiredLength(dto.PeriodLabel, "PeriodLabel", 2, 100, errors);
        ValidateOptionalLength(dto.ReferenceNumber, "ReferenceNumber", 120, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 1000, errors);

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid payment status.");

        if (!Enum.IsDefined(dto.PaymentMethod))
            AddError(errors, "PaymentMethod", "Invalid payment method.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdatePayment(UpdateRentPaymentDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.PropertyId == Guid.Empty)
            AddError(errors, "PropertyId", "PropertyId is required.");

        if (dto.UnitId == Guid.Empty)
            AddError(errors, "UnitId", "UnitId is required.");

        if (dto.Amount <= 0)
            AddError(errors, "Amount", "Amount must be greater than 0.");

        ValidateRequiredLength(dto.PeriodLabel, "PeriodLabel", 2, 100, errors);
        ValidateOptionalLength(dto.ReferenceNumber, "ReferenceNumber", 120, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 1000, errors);

        if (!Enum.IsDefined(dto.Status))
            AddError(errors, "Status", "Invalid payment status.");

        if (!Enum.IsDefined(dto.PaymentMethod))
            AddError(errors, "PaymentMethod", "Invalid payment method.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePatchPayment(PatchRentPaymentDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.Amount is <= 0)
            AddError(errors, "Amount", "Amount must be greater than 0.");

        if (dto.PeriodLabel is not null)
            ValidateRequiredLength(dto.PeriodLabel, "PeriodLabel", 2, 100, errors);

        ValidateOptionalLength(dto.ReferenceNumber, "ReferenceNumber", 120, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 1000, errors);

        if (dto.Status.HasValue && !Enum.IsDefined(dto.Status.Value))
            AddError(errors, "Status", "Invalid payment status.");

        if (dto.PaymentMethod.HasValue && !Enum.IsDefined(dto.PaymentMethod.Value))
            AddError(errors, "PaymentMethod", "Invalid payment method.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePaymentQuery(RentPaymentQueryDto query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (query.Page < 1)
            AddError(errors, "Page", "Page must be at least 1.");

        if (query.PageSize is < 1 or > 100)
            AddError(errors, "PageSize", "PageSize must be between 1 and 100.");

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
            AddError(errors, "Status", "Invalid payment status.");

        if (query.PaymentMethod.HasValue && !Enum.IsDefined(query.PaymentMethod.Value))
            AddError(errors, "PaymentMethod", "Invalid payment method.");

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateCreateExpense(CreateExpenseDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.PropertyId == Guid.Empty)
            AddError(errors, "PropertyId", "PropertyId is required.");

        ValidateRequiredLength(dto.Title, "Title", 2, 200, errors);

        if (dto.Amount <= 0)
            AddError(errors, "Amount", "Amount must be greater than 0.");

        if (!Enum.IsDefined(dto.Category))
            AddError(errors, "Category", "Invalid expense category.");

        ValidateOptionalLength(dto.VendorName, "VendorName", 150, errors);
        ValidateOptionalUrl(dto.ReceiptUrl, "ReceiptUrl", 500, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 1000, errors);

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateUpdateExpense(UpdateExpenseDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.PropertyId == Guid.Empty)
            AddError(errors, "PropertyId", "PropertyId is required.");

        ValidateRequiredLength(dto.Title, "Title", 2, 200, errors);

        if (dto.Amount <= 0)
            AddError(errors, "Amount", "Amount must be greater than 0.");

        if (!Enum.IsDefined(dto.Category))
            AddError(errors, "Category", "Invalid expense category.");

        ValidateOptionalLength(dto.VendorName, "VendorName", 150, errors);
        ValidateOptionalUrl(dto.ReceiptUrl, "ReceiptUrl", 500, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 1000, errors);

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidatePatchExpense(PatchExpenseDto dto)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (dto.Title is not null)
            ValidateRequiredLength(dto.Title, "Title", 2, 200, errors);

        if (dto.Amount is <= 0)
            AddError(errors, "Amount", "Amount must be greater than 0.");

        if (dto.Category.HasValue && !Enum.IsDefined(dto.Category.Value))
            AddError(errors, "Category", "Invalid expense category.");

        ValidateOptionalLength(dto.VendorName, "VendorName", 150, errors);
        ValidateOptionalUrl(dto.ReceiptUrl, "ReceiptUrl", 500, errors);
        ValidateOptionalLength(dto.Notes, "Notes", 1000, errors);

        return ToResult(errors);
    }

    public Dictionary<string, string[]> ValidateExpenseQuery(ExpenseQueryDto query)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (query.Page < 1)
            AddError(errors, "Page", "Page must be at least 1.");

        if (query.PageSize is < 1 or > 100)
            AddError(errors, "PageSize", "PageSize must be between 1 and 100.");

        if (query.Category.HasValue && !Enum.IsDefined(query.Category.Value))
            AddError(errors, "Category", "Invalid expense category.");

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

    private static void ValidateOptionalLength(string? value, string fieldName, int maxLength, Dictionary<string, List<string>> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maxLength)
            AddError(errors, fieldName, $"{fieldName} must not exceed {maxLength} characters.");
    }

    private static void ValidateOptionalUrl(string? value, string fieldName, int maxLength, Dictionary<string, List<string>> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            AddError(errors, fieldName, $"{fieldName} must not exceed {maxLength} characters.");

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            AddError(errors, fieldName, $"{fieldName} must be a valid HTTP or HTTPS URL.");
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
