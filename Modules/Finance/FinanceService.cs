using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Common;
using NarrpratyApi.Data;

namespace NarrpratyApi.Modules.Finance;

public class FinanceService(AppDbContext db) : IFinanceService
{
    public async Task<PagedResult<RentPaymentResponseDto>> GetRentPaymentsAsync(RentPaymentQueryDto query, CancellationToken ct = default)
    {
        IQueryable<RentPaymentModel> paymentsQuery = db.RentPayments
            .AsNoTracking()
            .Include(p => p.Property)
            .Include(p => p.Unit);

        if (query.IncludeDeleted)
            paymentsQuery = paymentsQuery.IgnoreQueryFilters();

        if (query.PropertyId.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.PropertyId == query.PropertyId.Value);

        if (query.UnitId.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.UnitId == query.UnitId.Value);

        if (query.TenantId.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.TenantId == query.TenantId.Value);

        if (query.Status.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.Status == query.Status.Value);

        if (query.PaymentMethod.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.PaymentMethod == query.PaymentMethod.Value);

        if (query.FromDueDate.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.DueDate >= query.FromDueDate.Value);

        if (query.ToDueDate.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.DueDate <= query.ToDueDate.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            paymentsQuery = paymentsQuery.Where(p =>
                p.PeriodLabel.ToLower().Contains(term) ||
                (p.ReferenceNumber != null && p.ReferenceNumber.ToLower().Contains(term)) ||
                p.Property.Name.ToLower().Contains(term) ||
                p.Unit.UnitNumber.ToLower().Contains(term));
        }

        paymentsQuery = ApplyPaymentSorting(paymentsQuery, query.SortBy, query.SortOrder);

        var totalCount = await paymentsQuery.CountAsync(ct);
        var items = await paymentsQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<RentPaymentResponseDto>(
            items.Select(p => p.ToResponseDto()).ToList(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<RentPaymentResponseDto?> GetRentPaymentByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default)
    {
        IQueryable<RentPaymentModel> query = db.RentPayments
            .AsNoTracking()
            .Include(p => p.Property)
            .Include(p => p.Unit);

        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        var payment = await query.FirstOrDefaultAsync(p => p.Id == id, ct);
        return payment?.ToResponseDto();
    }

    public async Task<ServiceResult<RentPaymentResponseDto>> CreateRentPaymentAsync(CreateRentPaymentDto dto, CancellationToken ct = default)
    {
        var unitValid = await db.PropertyUnits.AnyAsync(u => u.Id == dto.UnitId && u.PropertyId == dto.PropertyId, ct);
        if (!unitValid)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Unit '{dto.UnitId}' does not exist on property '{dto.PropertyId}'.");

        var entity = dto.ToEntity();
        db.RentPayments.Add(entity);
        await db.SaveChangesAsync(ct);

        var created = await GetRentPaymentByIdAsync(entity.Id, ct: ct);
        return ServiceResult<RentPaymentResponseDto>.Created(created!);
    }

    public async Task<ServiceResult<RentPaymentResponseDto>> UpdateRentPaymentAsync(Guid id, UpdateRentPaymentDto dto, CancellationToken ct = default)
    {
        var payment = await db.RentPayments
            .Include(p => p.Property)
            .Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (payment is null)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status404NotFound, $"Rent payment '{id}' was not found.");

        var unitValid = await db.PropertyUnits.AnyAsync(u => u.Id == dto.UnitId && u.PropertyId == dto.PropertyId, ct);
        if (!unitValid)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Unit '{dto.UnitId}' does not exist on property '{dto.PropertyId}'.");

        payment.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        var updated = await GetRentPaymentByIdAsync(payment.Id, ct: ct);
        return ServiceResult<RentPaymentResponseDto>.Ok(updated!);
    }

    public async Task<ServiceResult<RentPaymentResponseDto>> PatchRentPaymentAsync(Guid id, PatchRentPaymentDto dto, CancellationToken ct = default)
    {
        var payment = await db.RentPayments
            .Include(p => p.Property)
            .Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (payment is null)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status404NotFound, $"Rent payment '{id}' was not found.");

        payment.ApplyPatch(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<RentPaymentResponseDto>.Ok(payment.ToResponseDto());
    }

    public async Task<ServiceResult<RentPaymentResponseDto>> MarkRentPaymentPaidAsync(Guid id, MarkPaymentPaidDto dto, CancellationToken ct = default)
    {
        var payment = await db.RentPayments
            .Include(p => p.Property)
            .Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (payment is null)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status404NotFound, $"Rent payment '{id}' was not found.");

        var now = DateTimeOffset.UtcNow;
        payment.Status = PaymentStatus.Paid;
        payment.PaidDate = dto.PaidDate ?? now;

        if (dto.PaymentMethod.HasValue)
            payment.PaymentMethod = dto.PaymentMethod.Value;

        if (!string.IsNullOrWhiteSpace(dto.ReferenceNumber))
            payment.ReferenceNumber = dto.ReferenceNumber.Trim();

        payment.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        return ServiceResult<RentPaymentResponseDto>.Ok(payment.ToResponseDto());
    }

    public async Task<ServiceResult> DeleteRentPaymentAsync(Guid id, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<RentPaymentModel> query = db.RentPayments;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var payment = await query.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payment is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"Rent payment '{id}' was not found.");

        if (permanent)
        {
            db.RentPayments.Remove(payment);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            payment.IsDeleted = true;
            payment.DeletedAt = now;
            payment.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<RentPaymentResponseDto>> RestoreRentPaymentAsync(Guid id, CancellationToken ct = default)
    {
        var payment = await db.RentPayments
            .IgnoreQueryFilters()
            .Include(p => p.Property)
            .Include(p => p.Unit)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (payment is null)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status404NotFound, $"Rent payment '{id}' was not found.");

        if (!payment.IsDeleted)
            return ServiceResult<RentPaymentResponseDto>.Fail(StatusCodes.Status409Conflict, $"Rent payment '{id}' is not deleted.");

        payment.IsDeleted = false;
        payment.DeletedAt = null;
        payment.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<RentPaymentResponseDto>.Ok(payment.ToResponseDto());
    }

    public async Task<PagedResult<ExpenseResponseDto>> GetExpensesAsync(ExpenseQueryDto query, CancellationToken ct = default)
    {
        IQueryable<ExpenseModel> expensesQuery = db.Expenses
            .AsNoTracking()
            .Include(e => e.Property)
            .Include(e => e.Unit);

        if (query.IncludeDeleted)
            expensesQuery = expensesQuery.IgnoreQueryFilters();

        if (query.PropertyId.HasValue)
            expensesQuery = expensesQuery.Where(e => e.PropertyId == query.PropertyId.Value);

        if (query.UnitId.HasValue)
            expensesQuery = expensesQuery.Where(e => e.UnitId == query.UnitId.Value);

        if (query.Category.HasValue)
            expensesQuery = expensesQuery.Where(e => e.Category == query.Category.Value);

        if (query.FromDate.HasValue)
            expensesQuery = expensesQuery.Where(e => e.ExpenseDate >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            expensesQuery = expensesQuery.Where(e => e.ExpenseDate <= query.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            expensesQuery = expensesQuery.Where(e =>
                e.Title.ToLower().Contains(term) ||
                (e.VendorName != null && e.VendorName.ToLower().Contains(term)) ||
                e.Property.Name.ToLower().Contains(term));
        }

        expensesQuery = ApplyExpenseSorting(expensesQuery, query.SortBy, query.SortOrder);

        var totalCount = await expensesQuery.CountAsync(ct);
        var items = await expensesQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<ExpenseResponseDto>(
            items.Select(e => e.ToResponseDto()).ToList(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<ExpenseResponseDto?> GetExpenseByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default)
    {
        IQueryable<ExpenseModel> query = db.Expenses
            .AsNoTracking()
            .Include(e => e.Property)
            .Include(e => e.Unit);

        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        var expense = await query.FirstOrDefaultAsync(e => e.Id == id, ct);
        return expense?.ToResponseDto();
    }

    public async Task<ServiceResult<ExpenseResponseDto>> CreateExpenseAsync(CreateExpenseDto dto, CancellationToken ct = default)
    {
        var propertyExists = await db.Properties.AnyAsync(p => p.Id == dto.PropertyId, ct);
        if (!propertyExists)
            return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Property '{dto.PropertyId}' does not exist.");

        if (dto.UnitId.HasValue)
        {
            var unitValid = await db.PropertyUnits.AnyAsync(u => u.Id == dto.UnitId.Value && u.PropertyId == dto.PropertyId, ct);
            if (!unitValid)
                return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Unit '{dto.UnitId}' does not exist on property '{dto.PropertyId}'.");
        }

        var entity = dto.ToEntity();
        db.Expenses.Add(entity);
        await db.SaveChangesAsync(ct);

        var created = await GetExpenseByIdAsync(entity.Id, ct: ct);
        return ServiceResult<ExpenseResponseDto>.Created(created!);
    }

    public async Task<ServiceResult<ExpenseResponseDto>> UpdateExpenseAsync(Guid id, UpdateExpenseDto dto, CancellationToken ct = default)
    {
        var expense = await db.Expenses.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (expense is null)
            return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status404NotFound, $"Expense '{id}' was not found.");

        var propertyExists = await db.Properties.AnyAsync(p => p.Id == dto.PropertyId, ct);
        if (!propertyExists)
            return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Property '{dto.PropertyId}' does not exist.");

        if (dto.UnitId.HasValue)
        {
            var unitValid = await db.PropertyUnits.AnyAsync(u => u.Id == dto.UnitId.Value && u.PropertyId == dto.PropertyId, ct);
            if (!unitValid)
                return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Unit '{dto.UnitId}' does not exist on property '{dto.PropertyId}'.");
        }

        expense.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        var updated = await GetExpenseByIdAsync(expense.Id, ct: ct);
        return ServiceResult<ExpenseResponseDto>.Ok(updated!);
    }

    public async Task<ServiceResult<ExpenseResponseDto>> PatchExpenseAsync(Guid id, PatchExpenseDto dto, CancellationToken ct = default)
    {
        var expense = await db.Expenses
            .Include(e => e.Property)
            .Include(e => e.Unit)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (expense is null)
            return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status404NotFound, $"Expense '{id}' was not found.");

        expense.ApplyPatch(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<ExpenseResponseDto>.Ok(expense.ToResponseDto());
    }

    public async Task<ServiceResult> DeleteExpenseAsync(Guid id, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<ExpenseModel> query = db.Expenses;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var expense = await query.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (expense is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"Expense '{id}' was not found.");

        if (permanent)
        {
            db.Expenses.Remove(expense);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            expense.IsDeleted = true;
            expense.DeletedAt = now;
            expense.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<ExpenseResponseDto>> RestoreExpenseAsync(Guid id, CancellationToken ct = default)
    {
        var expense = await db.Expenses
            .IgnoreQueryFilters()
            .Include(e => e.Property)
            .Include(e => e.Unit)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (expense is null)
            return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status404NotFound, $"Expense '{id}' was not found.");

        if (!expense.IsDeleted)
            return ServiceResult<ExpenseResponseDto>.Fail(StatusCodes.Status409Conflict, $"Expense '{id}' is not deleted.");

        expense.IsDeleted = false;
        expense.DeletedAt = null;
        expense.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<ExpenseResponseDto>.Ok(expense.ToResponseDto());
    }

    public async Task<FinanceSummaryDto> GetFinanceSummaryAsync(
        Guid? propertyId = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken ct = default)
    {
        var paymentsQuery = db.RentPayments.AsNoTracking();
        var expensesQuery = db.Expenses.AsNoTracking();

        if (propertyId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(p => p.PropertyId == propertyId.Value);
            expensesQuery = expensesQuery.Where(e => e.PropertyId == propertyId.Value);
        }

        if (fromDate.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(p => p.DueDate >= fromDate.Value);
            expensesQuery = expensesQuery.Where(e => e.ExpenseDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(p => p.DueDate <= toDate.Value);
            expensesQuery = expensesQuery.Where(e => e.ExpenseDate <= toDate.Value);
        }

        var paymentStats = await paymentsQuery
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Total = g.Sum(x => x.Amount), Count = g.Count() })
            .ToListAsync(ct);

        var collectedTotal = paymentStats.FirstOrDefault(s => s.Status == PaymentStatus.Paid)?.Total ?? 0m;
        var pendingTotal = paymentStats.FirstOrDefault(s => s.Status == PaymentStatus.Pending)?.Total ?? 0m;
        var overdueTotal = paymentStats.FirstOrDefault(s => s.Status == PaymentStatus.Overdue)?.Total ?? 0m;

        var paidCount = paymentStats.FirstOrDefault(s => s.Status == PaymentStatus.Paid)?.Count ?? 0;
        var pendingCount = paymentStats.FirstOrDefault(s => s.Status == PaymentStatus.Pending)?.Count ?? 0;
        var overdueCount = paymentStats.FirstOrDefault(s => s.Status == PaymentStatus.Overdue)?.Count ?? 0;

        var expenseTotal = await expensesQuery.SumAsync(e => (decimal?)e.Amount, ct) ?? 0m;
        var expenseCount = await expensesQuery.CountAsync(ct);

        return new FinanceSummaryDto(
            collectedTotal,
            pendingTotal,
            overdueTotal,
            expenseTotal,
            collectedTotal - expenseTotal,
            paidCount,
            pendingCount,
            overdueCount,
            expenseCount);
    }

    private static IQueryable<RentPaymentModel> ApplyPaymentSorting(IQueryable<RentPaymentModel> query, string? sortBy, string? sortOrder)
    {
        var isAsc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "amount" => isAsc ? query.OrderBy(p => p.Amount) : query.OrderByDescending(p => p.Amount),
            "status" => isAsc ? query.OrderBy(p => p.Status) : query.OrderByDescending(p => p.Status),
            "paiddate" => isAsc ? query.OrderBy(p => p.PaidDate) : query.OrderByDescending(p => p.PaidDate),
            "createdat" => isAsc ? query.OrderBy(p => p.CreatedAt) : query.OrderByDescending(p => p.CreatedAt),
            _ => isAsc ? query.OrderBy(p => p.DueDate) : query.OrderByDescending(p => p.DueDate)
        };
    }

    private static IQueryable<ExpenseModel> ApplyExpenseSorting(IQueryable<ExpenseModel> query, string? sortBy, string? sortOrder)
    {
        var isAsc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "amount" => isAsc ? query.OrderBy(e => e.Amount) : query.OrderByDescending(e => e.Amount),
            "category" => isAsc ? query.OrderBy(e => e.Category) : query.OrderByDescending(e => e.Category),
            "title" => isAsc ? query.OrderBy(e => e.Title) : query.OrderByDescending(e => e.Title),
            "createdat" => isAsc ? query.OrderBy(e => e.CreatedAt) : query.OrderByDescending(e => e.CreatedAt),
            _ => isAsc ? query.OrderBy(e => e.ExpenseDate) : query.OrderByDescending(e => e.ExpenseDate)
        };
    }
}
