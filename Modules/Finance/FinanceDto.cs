namespace NarrpratyApi.Modules.Finance;

public record RentPaymentResponseDto(
    Guid Id,
    Guid PropertyId,
    string? PropertyName,
    Guid UnitId,
    string? UnitNumber,
    Guid? TenantId,
    decimal Amount,
    DateTimeOffset DueDate,
    DateTimeOffset? PaidDate,
    PaymentStatus Status,
    PaymentMethod PaymentMethod,
    string PeriodLabel,
    string? ReferenceNumber,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record CreateRentPaymentDto(
    Guid PropertyId,
    Guid UnitId,
    decimal Amount,
    DateTimeOffset DueDate,
    string PeriodLabel,
    Guid? TenantId = null,
    PaymentStatus Status = PaymentStatus.Pending,
    PaymentMethod PaymentMethod = PaymentMethod.AchTransfer,
    DateTimeOffset? PaidDate = null,
    string? ReferenceNumber = null,
    string? Notes = null
);

public record UpdateRentPaymentDto(
    Guid PropertyId,
    Guid UnitId,
    Guid? TenantId,
    decimal Amount,
    DateTimeOffset DueDate,
    DateTimeOffset? PaidDate,
    PaymentStatus Status,
    PaymentMethod PaymentMethod,
    string PeriodLabel,
    string? ReferenceNumber,
    string? Notes
);

public record PatchRentPaymentDto(
    decimal? Amount = null,
    DateTimeOffset? DueDate = null,
    DateTimeOffset? PaidDate = null,
    PaymentStatus? Status = null,
    PaymentMethod? PaymentMethod = null,
    string? PeriodLabel = null,
    string? ReferenceNumber = null,
    string? Notes = null
);

public record MarkPaymentPaidDto(
    PaymentMethod? PaymentMethod = null,
    DateTimeOffset? PaidDate = null,
    string? ReferenceNumber = null
);

public record RentPaymentQueryDto(
    Guid? PropertyId = null,
    Guid? UnitId = null,
    Guid? TenantId = null,
    PaymentStatus? Status = null,
    PaymentMethod? PaymentMethod = null,
    string? Search = null,
    DateTimeOffset? FromDueDate = null,
    DateTimeOffset? ToDueDate = null,
    bool IncludeDeleted = false,
    string? SortBy = "dueDate",
    string? SortOrder = "desc",
    int Page = 1,
    int PageSize = 20
);

public record ExpenseResponseDto(
    Guid Id,
    Guid PropertyId,
    string? PropertyName,
    Guid? UnitId,
    string? UnitNumber,
    string Title,
    ExpenseCategory Category,
    decimal Amount,
    DateTimeOffset ExpenseDate,
    string? VendorName,
    string? ReceiptUrl,
    string? Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record CreateExpenseDto(
    Guid PropertyId,
    string Title,
    ExpenseCategory Category,
    decimal Amount,
    DateTimeOffset ExpenseDate,
    Guid? UnitId = null,
    string? VendorName = null,
    string? ReceiptUrl = null,
    string? Notes = null
);

public record UpdateExpenseDto(
    Guid PropertyId,
    Guid? UnitId,
    string Title,
    ExpenseCategory Category,
    decimal Amount,
    DateTimeOffset ExpenseDate,
    string? VendorName,
    string? ReceiptUrl,
    string? Notes
);

public record PatchExpenseDto(
    string? Title = null,
    ExpenseCategory? Category = null,
    decimal? Amount = null,
    DateTimeOffset? ExpenseDate = null,
    string? VendorName = null,
    string? ReceiptUrl = null,
    string? Notes = null
);

public record ExpenseQueryDto(
    Guid? PropertyId = null,
    Guid? UnitId = null,
    ExpenseCategory? Category = null,
    string? Search = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    bool IncludeDeleted = false,
    string? SortBy = "expenseDate",
    string? SortOrder = "desc",
    int Page = 1,
    int PageSize = 20
);

public record FinanceSummaryDto(
    decimal CollectedTotal,
    decimal PendingTotal,
    decimal OverdueTotal,
    decimal TotalExpenses,
    decimal NetOperatingIncome,
    int PaidCount,
    int PendingCount,
    int OverdueCount,
    int ExpenseCount
);
