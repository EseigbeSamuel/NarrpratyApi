using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Finance;

public interface IFinanceService
{
    Task<PagedResult<RentPaymentResponseDto>> GetRentPaymentsAsync(RentPaymentQueryDto query, CancellationToken ct = default);
    Task<RentPaymentResponseDto?> GetRentPaymentByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<ServiceResult<RentPaymentResponseDto>> CreateRentPaymentAsync(CreateRentPaymentDto dto, CancellationToken ct = default);
    Task<ServiceResult<RentPaymentResponseDto>> UpdateRentPaymentAsync(Guid id, UpdateRentPaymentDto dto, CancellationToken ct = default);
    Task<ServiceResult<RentPaymentResponseDto>> PatchRentPaymentAsync(Guid id, PatchRentPaymentDto dto, CancellationToken ct = default);
    Task<ServiceResult<RentPaymentResponseDto>> MarkRentPaymentPaidAsync(Guid id, MarkPaymentPaidDto dto, CancellationToken ct = default);
    Task<ServiceResult> DeleteRentPaymentAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<RentPaymentResponseDto>> RestoreRentPaymentAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<ExpenseResponseDto>> GetExpensesAsync(ExpenseQueryDto query, CancellationToken ct = default);
    Task<ExpenseResponseDto?> GetExpenseByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<ServiceResult<ExpenseResponseDto>> CreateExpenseAsync(CreateExpenseDto dto, CancellationToken ct = default);
    Task<ServiceResult<ExpenseResponseDto>> UpdateExpenseAsync(Guid id, UpdateExpenseDto dto, CancellationToken ct = default);
    Task<ServiceResult<ExpenseResponseDto>> PatchExpenseAsync(Guid id, PatchExpenseDto dto, CancellationToken ct = default);
    Task<ServiceResult> DeleteExpenseAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<ExpenseResponseDto>> RestoreExpenseAsync(Guid id, CancellationToken ct = default);

    Task<FinanceSummaryDto> GetFinanceSummaryAsync(Guid? propertyId = null, DateTimeOffset? fromDate = null, DateTimeOffset? toDate = null, CancellationToken ct = default);
}
