using NarrpratyApi.Modules.Property;

namespace NarrpratyApi.Modules.Finance;

public class RentPaymentModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PropertyId { get; set; }
    public Guid UnitId { get; set; }
    public Guid? TenantId { get; set; }
    public decimal Amount { get; set; }
    public DateTimeOffset DueDate { get; set; }
    public DateTimeOffset? PaidDate { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.AchTransfer;
    public string PeriodLabel { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public PropertyModel Property { get; set; } = null!;
    public PropertyUnitModel Unit { get; set; } = null!;
}

public class ExpenseModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PropertyId { get; set; }
    public Guid? UnitId { get; set; }
    public string Title { get; set; } = string.Empty;
    public ExpenseCategory Category { get; set; } = ExpenseCategory.Maintenance;
    public decimal Amount { get; set; }
    public DateTimeOffset ExpenseDate { get; set; } = DateTimeOffset.UtcNow;
    public string? VendorName { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public PropertyModel Property { get; set; } = null!;
    public PropertyUnitModel? Unit { get; set; }
}
