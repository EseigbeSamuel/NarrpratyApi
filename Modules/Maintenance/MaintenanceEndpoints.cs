using Microsoft.AspNetCore.Mvc;
using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Maintenance;

public static class MaintenanceEndpoints
{
    public static IEndpointRouteBuilder MapMaintenanceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/maintenance")
            .WithTags("Maintenance");

        var tickets = group.MapGroup("/tickets")
            .WithTags("Maintenance Tickets");

        tickets.MapGet("/", GetMaintenanceTicketsAsync)
            .WithName("GetMaintenanceTickets")
            .WithSummary("Get paginated list of maintenance tickets with filtering and sorting")
            .Produces<PagedResult<MaintenanceTicketResponseDto>>()
            .ProducesValidationProblem();

        tickets.MapGet("/{id:guid}", GetMaintenanceTicketByIdAsync)
            .WithName("GetMaintenanceTicketById")
            .WithSummary("Get a maintenance ticket with its comments by ID")
            .Produces<MaintenanceTicketDetailResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapPost("/", CreateMaintenanceTicketAsync)
            .WithName("CreateMaintenanceTicket")
            .WithSummary("Create a new maintenance ticket")
            .Produces<MaintenanceTicketDetailResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        tickets.MapPut("/{id:guid}", UpdateMaintenanceTicketAsync)
            .WithName("UpdateMaintenanceTicket")
            .WithSummary("Fully update an existing maintenance ticket")
            .Produces<MaintenanceTicketDetailResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapPatch("/{id:guid}", PatchMaintenanceTicketAsync)
            .WithName("PatchMaintenanceTicket")
            .WithSummary("Partially update an existing maintenance ticket")
            .Produces<MaintenanceTicketDetailResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapPatch("/{id:guid}/status", UpdateMaintenanceTicketStatusAsync)
            .WithName("UpdateMaintenanceTicketStatus")
            .WithSummary("Update ticket status, optional actual cost, and resolution notes")
            .Produces<MaintenanceTicketDetailResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapPatch("/{id:guid}/assign", AssignMaintenanceTicketAsync)
            .WithName("AssignMaintenanceTicket")
            .WithSummary("Assign or unassign a user to a maintenance ticket")
            .Produces<MaintenanceTicketDetailResponseDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapDelete("/{id:guid}", DeleteMaintenanceTicketAsync)
            .WithName("DeleteMaintenanceTicket")
            .WithSummary("Soft-delete a maintenance ticket, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapPost("/{id:guid}/restore", RestoreMaintenanceTicketAsync)
            .WithName("RestoreMaintenanceTicket")
            .WithSummary("Restore a soft-deleted maintenance ticket")
            .Produces<MaintenanceTicketDetailResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        tickets.MapGet("/{ticketId:guid}/comments", GetMaintenanceTicketCommentsAsync)
            .WithName("GetMaintenanceTicketComments")
            .WithSummary("Get all comments/work logs for a maintenance ticket")
            .Produces<IReadOnlyList<MaintenanceCommentResponseDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        tickets.MapPost("/{ticketId:guid}/comments", AddMaintenanceTicketCommentAsync)
            .WithName("AddMaintenanceTicketComment")
            .WithSummary("Add a comment/work log entry to a maintenance ticket")
            .Produces<MaintenanceCommentResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/summary", GetMaintenanceSummaryAsync)
            .WithName("GetMaintenanceSummary")
            .WithSummary("Get aggregated maintenance ticket counts and cost summary")
            .Produces<MaintenanceSummaryDto>();

        return app;
    }

    private static async Task<IResult> GetMaintenanceTicketsAsync(
        [AsParameters] MaintenanceQueryDto query,
        MaintenanceValidator validator,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var errors = validator.ValidateQuery(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await maintenanceService.GetMaintenanceTicketsAsync(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetMaintenanceTicketByIdAsync(
        Guid id,
        [FromQuery] bool includeDeleted,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var ticket = await maintenanceService.GetMaintenanceTicketByIdAsync(id, includeDeleted, ct);
        return ticket is not null
            ? Results.Ok(ticket)
            : Results.Problem(detail: $"Maintenance ticket '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreateMaintenanceTicketAsync(
        CreateMaintenanceTicketDto dto,
        MaintenanceValidator validator,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await maintenanceService.CreateMaintenanceTicketAsync(dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetMaintenanceTicketById", new { id = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateMaintenanceTicketAsync(
        Guid id,
        UpdateMaintenanceTicketDto dto,
        MaintenanceValidator validator,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await maintenanceService.UpdateMaintenanceTicketAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> PatchMaintenanceTicketAsync(
        Guid id,
        PatchMaintenanceTicketDto dto,
        MaintenanceValidator validator,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var errors = validator.ValidatePatch(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await maintenanceService.PatchMaintenanceTicketAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateMaintenanceTicketStatusAsync(
        Guid id,
        UpdateMaintenanceStatusDto dto,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(dto.Status))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["Status"] = ["Invalid maintenance status."]
            });
        }

        var result = await maintenanceService.UpdateMaintenanceTicketStatusAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> AssignMaintenanceTicketAsync(
        Guid id,
        AssignMaintenanceTicketDto dto,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var result = await maintenanceService.AssignMaintenanceTicketAsync(id, dto.AssignedToUserId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeleteMaintenanceTicketAsync(
        Guid id,
        [FromQuery] bool permanent,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var result = await maintenanceService.DeleteMaintenanceTicketAsync(id, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RestoreMaintenanceTicketAsync(
        Guid id,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var result = await maintenanceService.RestoreMaintenanceTicketAsync(id, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetMaintenanceTicketCommentsAsync(
        Guid ticketId,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var result = await maintenanceService.GetMaintenanceTicketCommentsAsync(ticketId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> AddMaintenanceTicketCommentAsync(
        Guid ticketId,
        CreateMaintenanceCommentDto dto,
        MaintenanceValidator validator,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var errors = validator.ValidateComment(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await maintenanceService.AddMaintenanceTicketCommentAsync(ticketId, dto, ct);
        return result.IsSuccess
            ? Results.Created($"/api/maintenance/tickets/{ticketId}/comments", result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetMaintenanceSummaryAsync(
        [FromQuery] Guid? propertyId,
        IMaintenanceService maintenanceService,
        CancellationToken ct)
    {
        var summary = await maintenanceService.GetMaintenanceSummaryAsync(propertyId, ct);
        return Results.Ok(summary);
    }

    private static IResult ToProblemResult(int statusCode, string? error) =>
        Results.Problem(detail: error ?? "An error occurred.", statusCode: statusCode);
}
