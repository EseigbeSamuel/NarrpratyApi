using Microsoft.AspNetCore.Mvc;
using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Finance;

public static class FinanceEndpoints
{
    public static IEndpointRouteBuilder MapFinanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance")
            .WithTags("Finance");

        // Rent Payments
        var payments = group.MapGroup("/payments")
            .WithTags("Rent Payments");

        payments.MapGet("/", GetRentPaymentsAsync)
            .WithName("GetRentPayments")
            .WithSummary("Get paginated list of rent payments with filtering and sorting")
            .Produces<PagedResult<RentPaymentResponseDto>>()
            .ProducesValidationProblem();

        payments.MapGet("/{id:guid}", GetRentPaymentByIdAsync)
            .WithName("GetRentPaymentById")
            .WithSummary("Get a single rent payment by ID")
            .Produces<RentPaymentResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        payments.MapPost("/", CreateRentPaymentAsync)
            .WithName("CreateRentPayment")
            .WithSummary("Create a new rent payment")
            .Produces<RentPaymentResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        payments.MapPut("/{id:guid}", UpdateRentPaymentAsync)
            .WithName("UpdateRentPayment")
            .WithSummary("Fully update an existing rent payment")
            .Produces<RentPaymentResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        payments.MapPatch("/{id:guid}", PatchRentPaymentAsync)
            .WithName("PatchRentPayment")
            .WithSummary("Partially update an existing rent payment")
            .Produces<RentPaymentResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        payments.MapPost("/{id:guid}/mark-paid", MarkRentPaymentPaidAsync)
            .WithName("MarkRentPaymentPaid")
            .WithSummary("Mark a rent payment as paid")
            .Produces<RentPaymentResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        payments.MapDelete("/{id:guid}", DeleteRentPaymentAsync)
            .WithName("DeleteRentPayment")
            .WithSummary("Soft-delete a rent payment, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        payments.MapPost("/{id:guid}/restore", RestoreRentPaymentAsync)
            .WithName("RestoreRentPayment")
            .WithSummary("Restore a soft-deleted rent payment")
            .Produces<RentPaymentResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // Expenses
        var expenses = group.MapGroup("/expenses")
            .WithTags("Expenses");

        expenses.MapGet("/", GetExpensesAsync)
            .WithName("GetExpenses")
            .WithSummary("Get paginated list of expenses with filtering and sorting")
            .Produces<PagedResult<ExpenseResponseDto>>()
            .ProducesValidationProblem();

        expenses.MapGet("/{id:guid}", GetExpenseByIdAsync)
            .WithName("GetExpenseById")
            .WithSummary("Get a single expense by ID")
            .Produces<ExpenseResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        expenses.MapPost("/", CreateExpenseAsync)
            .WithName("CreateExpense")
            .WithSummary("Create a new expense")
            .Produces<ExpenseResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        expenses.MapPut("/{id:guid}", UpdateExpenseAsync)
            .WithName("UpdateExpense")
            .WithSummary("Fully update an existing expense")
            .Produces<ExpenseResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        expenses.MapPatch("/{id:guid}", PatchExpenseAsync)
            .WithName("PatchExpense")
            .WithSummary("Partially update an existing expense")
            .Produces<ExpenseResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        expenses.MapDelete("/{id:guid}", DeleteExpenseAsync)
            .WithName("DeleteExpense")
            .WithSummary("Soft-delete an expense, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        expenses.MapPost("/{id:guid}/restore", RestoreExpenseAsync)
            .WithName("RestoreExpense")
            .WithSummary("Restore a soft-deleted expense")
            .Produces<ExpenseResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // Financial Summary
        group.MapGet("/summary", GetFinanceSummaryAsync)
            .WithName("GetFinanceSummary")
            .WithSummary("Get aggregated rent collection, expenses, and net operating income summary")
            .Produces<FinanceSummaryDto>();

        return app;
    }

    private static async Task<IResult> GetRentPaymentsAsync(
        [AsParameters] RentPaymentQueryDto query,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePaymentQuery(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.GetRentPaymentsAsync(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetRentPaymentByIdAsync(
        Guid id,
        [FromQuery] bool includeDeleted,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var payment = await financeService.GetRentPaymentByIdAsync(id, includeDeleted, ct);
        return payment is not null
            ? Results.Ok(payment)
            : Results.Problem(detail: $"Rent payment '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreateRentPaymentAsync(
        CreateRentPaymentDto dto,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreatePayment(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.CreateRentPaymentAsync(dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetRentPaymentById", new { id = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateRentPaymentAsync(
        Guid id,
        UpdateRentPaymentDto dto,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdatePayment(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.UpdateRentPaymentAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> PatchRentPaymentAsync(
        Guid id,
        PatchRentPaymentDto dto,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePatchPayment(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.PatchRentPaymentAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> MarkRentPaymentPaidAsync(
        Guid id,
        MarkPaymentPaidDto? dto,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var result = await financeService.MarkRentPaymentPaidAsync(id, dto ?? new MarkPaymentPaidDto(), ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeleteRentPaymentAsync(
        Guid id,
        [FromQuery] bool permanent,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var result = await financeService.DeleteRentPaymentAsync(id, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RestoreRentPaymentAsync(
        Guid id,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var result = await financeService.RestoreRentPaymentAsync(id, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetExpensesAsync(
        [AsParameters] ExpenseQueryDto query,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidateExpenseQuery(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.GetExpensesAsync(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetExpenseByIdAsync(
        Guid id,
        [FromQuery] bool includeDeleted,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var expense = await financeService.GetExpenseByIdAsync(id, includeDeleted, ct);
        return expense is not null
            ? Results.Ok(expense)
            : Results.Problem(detail: $"Expense '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreateExpenseAsync(
        CreateExpenseDto dto,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreateExpense(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.CreateExpenseAsync(dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetExpenseById", new { id = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateExpenseAsync(
        Guid id,
        UpdateExpenseDto dto,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdateExpense(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.UpdateExpenseAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> PatchExpenseAsync(
        Guid id,
        PatchExpenseDto dto,
        FinanceValidator validator,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePatchExpense(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await financeService.PatchExpenseAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeleteExpenseAsync(
        Guid id,
        [FromQuery] bool permanent,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var result = await financeService.DeleteExpenseAsync(id, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RestoreExpenseAsync(
        Guid id,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var result = await financeService.RestoreExpenseAsync(id, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetFinanceSummaryAsync(
        [FromQuery] Guid? propertyId,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        IFinanceService financeService,
        CancellationToken ct)
    {
        var summary = await financeService.GetFinanceSummaryAsync(propertyId, fromDate, toDate, ct);
        return Results.Ok(summary);
    }

    private static IResult ToProblemResult(int statusCode, string? error) =>
        Results.Problem(detail: error ?? "An error occurred.", statusCode: statusCode);
}
