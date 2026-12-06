using Mapster;

namespace NarrpratyApi.Modules.Finance;

public static class FinanceMapper
{
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        config.NewConfig<CreateRentPaymentDto, RentPaymentModel>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Property)
            .Ignore(dest => dest.Unit)
            .Map(dest => dest.PeriodLabel, src => src.PeriodLabel.Trim())
            .Map(dest => dest.ReferenceNumber, src => string.IsNullOrWhiteSpace(src.ReferenceNumber) ? null : src.ReferenceNumber.Trim())
            .Map(dest => dest.Notes, src => string.IsNullOrWhiteSpace(src.Notes) ? null : src.Notes.Trim());

        config.NewConfig<CreateExpenseDto, ExpenseModel>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Property)
            .Ignore(dest => dest.Unit)
            .Map(dest => dest.Title, src => src.Title.Trim())
            .Map(dest => dest.VendorName, src => string.IsNullOrWhiteSpace(src.VendorName) ? null : src.VendorName.Trim())
            .Map(dest => dest.ReceiptUrl, src => string.IsNullOrWhiteSpace(src.ReceiptUrl) ? null : src.ReceiptUrl.Trim())
            .Map(dest => dest.Notes, src => string.IsNullOrWhiteSpace(src.Notes) ? null : src.Notes.Trim());
    }

    public static RentPaymentResponseDto ToResponseDto(this RentPaymentModel payment) =>
        new(
            payment.Id,
            payment.PropertyId,
            payment.Property?.Name,
            payment.UnitId,
            payment.Unit?.UnitNumber,
            payment.TenantId,
            payment.Amount,
            payment.DueDate,
            payment.PaidDate,
            payment.Status,
            payment.PaymentMethod,
            payment.PeriodLabel,
            payment.ReferenceNumber,
            payment.Notes,
            payment.CreatedAt,
            payment.UpdatedAt
        );

    public static ExpenseResponseDto ToResponseDto(this ExpenseModel expense) =>
        new(
            expense.Id,
            expense.PropertyId,
            expense.Property?.Name,
            expense.UnitId,
            expense.Unit?.UnitNumber,
            expense.Title,
            expense.Category,
            expense.Amount,
            expense.ExpenseDate,
            expense.VendorName,
            expense.ReceiptUrl,
            expense.Notes,
            expense.CreatedAt,
            expense.UpdatedAt
        );

    public static RentPaymentModel ToEntity(this CreateRentPaymentDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<RentPaymentModel>();
        entity.Id = Guid.NewGuid();
        entity.PaidDate = dto.Status == PaymentStatus.Paid ? (dto.PaidDate ?? now) : dto.PaidDate;
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static ExpenseModel ToEntity(this CreateExpenseDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<ExpenseModel>();
        entity.Id = Guid.NewGuid();
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static void ApplyUpdate(this RentPaymentModel payment, UpdateRentPaymentDto dto)
    {
        payment.PropertyId = dto.PropertyId;
        payment.UnitId = dto.UnitId;
        payment.TenantId = dto.TenantId;
        payment.Amount = dto.Amount;
        payment.DueDate = dto.DueDate;
        payment.PaidDate = dto.Status == PaymentStatus.Paid ? (dto.PaidDate ?? payment.PaidDate ?? DateTimeOffset.UtcNow) : dto.PaidDate;
        payment.Status = dto.Status;
        payment.PaymentMethod = dto.PaymentMethod;
        payment.PeriodLabel = dto.PeriodLabel.Trim();
        payment.ReferenceNumber = string.IsNullOrWhiteSpace(dto.ReferenceNumber) ? null : dto.ReferenceNumber.Trim();
        payment.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        payment.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyPatch(this RentPaymentModel payment, PatchRentPaymentDto dto)
    {
        if (dto.Amount.HasValue)
            payment.Amount = dto.Amount.Value;

        if (dto.DueDate.HasValue)
            payment.DueDate = dto.DueDate.Value;

        if (dto.PaidDate.HasValue)
            payment.PaidDate = dto.PaidDate.Value;

        if (dto.Status.HasValue)
        {
            payment.Status = dto.Status.Value;
            if (dto.Status.Value == PaymentStatus.Paid && !payment.PaidDate.HasValue)
                payment.PaidDate = DateTimeOffset.UtcNow;
        }

        if (dto.PaymentMethod.HasValue)
            payment.PaymentMethod = dto.PaymentMethod.Value;

        if (dto.PeriodLabel is not null)
            payment.PeriodLabel = dto.PeriodLabel.Trim();

        if (dto.ReferenceNumber is not null)
            payment.ReferenceNumber = string.IsNullOrWhiteSpace(dto.ReferenceNumber) ? null : dto.ReferenceNumber.Trim();

        if (dto.Notes is not null)
            payment.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        payment.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyUpdate(this ExpenseModel expense, UpdateExpenseDto dto)
    {
        expense.PropertyId = dto.PropertyId;
        expense.UnitId = dto.UnitId;
        expense.Title = dto.Title.Trim();
        expense.Category = dto.Category;
        expense.Amount = dto.Amount;
        expense.ExpenseDate = dto.ExpenseDate;
        expense.VendorName = string.IsNullOrWhiteSpace(dto.VendorName) ? null : dto.VendorName.Trim();
        expense.ReceiptUrl = string.IsNullOrWhiteSpace(dto.ReceiptUrl) ? null : dto.ReceiptUrl.Trim();
        expense.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        expense.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyPatch(this ExpenseModel expense, PatchExpenseDto dto)
    {
        if (dto.Title is not null)
            expense.Title = dto.Title.Trim();

        if (dto.Category.HasValue)
            expense.Category = dto.Category.Value;

        if (dto.Amount.HasValue)
            expense.Amount = dto.Amount.Value;

        if (dto.ExpenseDate.HasValue)
            expense.ExpenseDate = dto.ExpenseDate.Value;

        if (dto.VendorName is not null)
            expense.VendorName = string.IsNullOrWhiteSpace(dto.VendorName) ? null : dto.VendorName.Trim();

        if (dto.ReceiptUrl is not null)
            expense.ReceiptUrl = string.IsNullOrWhiteSpace(dto.ReceiptUrl) ? null : dto.ReceiptUrl.Trim();

        if (dto.Notes is not null)
            expense.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        expense.UpdatedAt = DateTimeOffset.UtcNow;
    }
}
