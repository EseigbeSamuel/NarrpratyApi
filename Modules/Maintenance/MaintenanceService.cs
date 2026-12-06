using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Common;
using NarrpratyApi.Data;

namespace NarrpratyApi.Modules.Maintenance;

public class MaintenanceService(AppDbContext db, ILogger<MaintenanceService> logger) : IMaintenanceService
{
    public async Task<PagedResult<MaintenanceTicketResponseDto>> GetMaintenanceTicketsAsync(MaintenanceQueryDto query, CancellationToken ct = default)
    {
        IQueryable<MaintenanceTicketModel> ticketsQuery = db.MaintenanceTickets
            .AsNoTracking()
            .Include(t => t.Property)
            .Include(t => t.Unit)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Comments);

        if (query.IncludeDeleted)
            ticketsQuery = ticketsQuery.IgnoreQueryFilters();

        if (query.PropertyId.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.PropertyId == query.PropertyId.Value);

        if (query.UnitId.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.UnitId == query.UnitId.Value);

        if (query.TenantId.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.TenantId == query.TenantId.Value);

        if (query.AssignedToUserId.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.AssignedToUserId == query.AssignedToUserId.Value);

        if (query.Category.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.Category == query.Category.Value);

        if (query.Priority.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.Priority == query.Priority.Value);

        if (query.Status.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.Status == query.Status.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            ticketsQuery = ticketsQuery.Where(t =>
                t.Title.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term) ||
                t.Property.Name.ToLower().Contains(term));
        }

        ticketsQuery = ApplySorting(ticketsQuery, query.SortBy, query.SortOrder);

        var totalCount = await ticketsQuery.CountAsync(ct);
        var items = await ticketsQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<MaintenanceTicketResponseDto>(
            items.Select(t => t.ToResponseDto()).ToList(),
            totalCount,
            query.Page,
            query.PageSize);
    }

    public async Task<MaintenanceTicketDetailResponseDto?> GetMaintenanceTicketByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default)
    {
        IQueryable<MaintenanceTicketModel> query = db.MaintenanceTickets
            .AsNoTracking()
            .Include(t => t.Property)
            .Include(t => t.Unit)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Comments);

        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        var ticket = await query.FirstOrDefaultAsync(t => t.Id == id, ct);
        return ticket?.ToDetailResponseDto();
    }

    public async Task<ServiceResult<MaintenanceTicketDetailResponseDto>> CreateMaintenanceTicketAsync(CreateMaintenanceTicketDto dto, CancellationToken ct = default)
    {
        var validationError = await ValidateRelationsAsync(dto.PropertyId, dto.UnitId, dto.AssignedToUserId, ct);
        if (validationError is not null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status400BadRequest, validationError);

        var entity = dto.ToEntity();
        db.MaintenanceTickets.Add(entity);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created maintenance ticket {TicketId} for property {PropertyId} with priority {Priority}", entity.Id, entity.PropertyId, entity.Priority);
        var created = await GetMaintenanceTicketByIdAsync(entity.Id, ct: ct);
        return ServiceResult<MaintenanceTicketDetailResponseDto>.Created(created!);
    }

    public async Task<ServiceResult<MaintenanceTicketDetailResponseDto>> UpdateMaintenanceTicketAsync(Guid id, UpdateMaintenanceTicketDto dto, CancellationToken ct = default)
    {
        var ticket = await db.MaintenanceTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (ticket is null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{id}' was not found.");

        var validationError = await ValidateRelationsAsync(dto.PropertyId, dto.UnitId, dto.AssignedToUserId, ct);
        if (validationError is not null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status400BadRequest, validationError);

        ticket.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        var updated = await GetMaintenanceTicketByIdAsync(ticket.Id, ct: ct);
        return ServiceResult<MaintenanceTicketDetailResponseDto>.Ok(updated!);
    }

    public async Task<ServiceResult<MaintenanceTicketDetailResponseDto>> PatchMaintenanceTicketAsync(Guid id, PatchMaintenanceTicketDto dto, CancellationToken ct = default)
    {
        var ticket = await db.MaintenanceTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (ticket is null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{id}' was not found.");

        ticket.ApplyPatch(dto);
        await db.SaveChangesAsync(ct);

        var updated = await GetMaintenanceTicketByIdAsync(ticket.Id, ct: ct);
        return ServiceResult<MaintenanceTicketDetailResponseDto>.Ok(updated!);
    }

    public async Task<ServiceResult<MaintenanceTicketDetailResponseDto>> UpdateMaintenanceTicketStatusAsync(Guid id, UpdateMaintenanceStatusDto dto, CancellationToken ct = default)
    {
        var ticket = await db.MaintenanceTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (ticket is null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{id}' was not found.");

        var now = DateTimeOffset.UtcNow;
        ticket.Status = dto.Status;
        if (dto.ActualCost.HasValue)
            ticket.ActualCost = dto.ActualCost.Value;

        if (!string.IsNullOrWhiteSpace(dto.ResolutionNotes))
            ticket.ResolutionNotes = dto.ResolutionNotes.Trim();

        ticket.ResolvedAt = dto.Status == MaintenanceStatus.Resolved ? (ticket.ResolvedAt ?? now) : null;
        ticket.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Updated maintenance ticket {TicketId} status to {Status}", ticket.Id, ticket.Status);

        var updated = await GetMaintenanceTicketByIdAsync(ticket.Id, ct: ct);
        return ServiceResult<MaintenanceTicketDetailResponseDto>.Ok(updated!);
    }

    public async Task<ServiceResult<MaintenanceTicketDetailResponseDto>> AssignMaintenanceTicketAsync(Guid id, Guid? assignedToUserId, CancellationToken ct = default)
    {
        var ticket = await db.MaintenanceTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (ticket is null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{id}' was not found.");

        if (assignedToUserId.HasValue && !await db.Users.AnyAsync(u => u.Id == assignedToUserId.Value, ct))
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status400BadRequest, $"User '{assignedToUserId}' does not exist.");

        ticket.AssignedToUserId = assignedToUserId;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var updated = await GetMaintenanceTicketByIdAsync(ticket.Id, ct: ct);
        return ServiceResult<MaintenanceTicketDetailResponseDto>.Ok(updated!);
    }

    public async Task<ServiceResult> DeleteMaintenanceTicketAsync(Guid id, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<MaintenanceTicketModel> query = db.MaintenanceTickets;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var ticket = await query.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (ticket is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{id}' was not found.");

        if (permanent)
        {
            db.MaintenanceTickets.Remove(ticket);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            ticket.IsDeleted = true;
            ticket.DeletedAt = now;
            ticket.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<MaintenanceTicketDetailResponseDto>> RestoreMaintenanceTicketAsync(Guid id, CancellationToken ct = default)
    {
        var ticket = await db.MaintenanceTickets
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (ticket is null)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{id}' was not found.");

        if (!ticket.IsDeleted)
            return ServiceResult<MaintenanceTicketDetailResponseDto>.Fail(StatusCodes.Status409Conflict, $"Maintenance ticket '{id}' is not deleted.");

        ticket.IsDeleted = false;
        ticket.DeletedAt = null;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var restored = await GetMaintenanceTicketByIdAsync(ticket.Id, ct: ct);
        return ServiceResult<MaintenanceTicketDetailResponseDto>.Ok(restored!);
    }

    public async Task<ServiceResult<IReadOnlyList<MaintenanceCommentResponseDto>>> GetMaintenanceTicketCommentsAsync(Guid ticketId, CancellationToken ct = default)
    {
        var exists = await db.MaintenanceTickets.AnyAsync(t => t.Id == ticketId, ct);
        if (!exists)
            return ServiceResult<IReadOnlyList<MaintenanceCommentResponseDto>>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{ticketId}' was not found.");

        var comments = await db.MaintenanceComments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => c.ToResponseDto())
            .ToListAsync(ct);

        return ServiceResult<IReadOnlyList<MaintenanceCommentResponseDto>>.Ok(comments);
    }

    public async Task<ServiceResult<MaintenanceCommentResponseDto>> AddMaintenanceTicketCommentAsync(Guid ticketId, CreateMaintenanceCommentDto dto, CancellationToken ct = default)
    {
        var ticket = await db.MaintenanceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            return ServiceResult<MaintenanceCommentResponseDto>.Fail(StatusCodes.Status404NotFound, $"Maintenance ticket '{ticketId}' was not found.");

        if (dto.AuthorUserId.HasValue && !await db.Users.AnyAsync(u => u.Id == dto.AuthorUserId.Value, ct))
            return ServiceResult<MaintenanceCommentResponseDto>.Fail(StatusCodes.Status400BadRequest, $"Author user '{dto.AuthorUserId}' does not exist.");

        var now = DateTimeOffset.UtcNow;
        var comment = new MaintenanceCommentModel
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            AuthorUserId = dto.AuthorUserId,
            AuthorName = dto.AuthorName.Trim(),
            Comment = dto.Comment.Trim(),
            IsInternal = dto.IsInternal,
            CreatedAt = now
        };

        db.MaintenanceComments.Add(comment);
        ticket.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        return ServiceResult<MaintenanceCommentResponseDto>.Created(comment.ToResponseDto());
    }

    public async Task<MaintenanceSummaryDto> GetMaintenanceSummaryAsync(Guid? propertyId = null, CancellationToken ct = default)
    {
        var query = db.MaintenanceTickets.AsNoTracking();
        if (propertyId.HasValue)
            query = query.Where(t => t.PropertyId == propertyId.Value);

        var statusCounts = await query
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var urgentCount = await query.CountAsync(t => t.Priority == MaintenancePriority.Urgent && t.Status != MaintenanceStatus.Resolved && t.Status != MaintenanceStatus.Cancelled, ct);
        var totalEstimated = await query.SumAsync(t => (decimal?)t.EstimatedCost, ct) ?? 0m;
        var totalActual = await query.SumAsync(t => t.ActualCost, ct) ?? 0m;

        return new MaintenanceSummaryDto(
            statusCounts.FirstOrDefault(s => s.Status == MaintenanceStatus.Open)?.Count ?? 0,
            statusCounts.FirstOrDefault(s => s.Status == MaintenanceStatus.InProgress)?.Count ?? 0,
            statusCounts.FirstOrDefault(s => s.Status == MaintenanceStatus.Resolved)?.Count ?? 0,
            statusCounts.FirstOrDefault(s => s.Status == MaintenanceStatus.Cancelled)?.Count ?? 0,
            urgentCount,
            totalEstimated,
            totalActual);
    }

    private async Task<string?> ValidateRelationsAsync(Guid propertyId, Guid? unitId, Guid? assignedToUserId, CancellationToken ct)
    {
        if (!await db.Properties.AnyAsync(p => p.Id == propertyId, ct))
            return $"Property '{propertyId}' does not exist.";

        if (unitId.HasValue && !await db.PropertyUnits.AnyAsync(u => u.Id == unitId.Value && u.PropertyId == propertyId, ct))
            return $"Unit '{unitId}' does not exist on property '{propertyId}'.";

        if (assignedToUserId.HasValue && !await db.Users.AnyAsync(u => u.Id == assignedToUserId.Value, ct))
            return $"Assigned user '{assignedToUserId}' does not exist.";

        return null;
    }

    private static IQueryable<MaintenanceTicketModel> ApplySorting(IQueryable<MaintenanceTicketModel> query, string? sortBy, string? sortOrder)
    {
        var isAsc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "priority" => isAsc ? query.OrderBy(t => t.Priority) : query.OrderByDescending(t => t.Priority),
            "status" => isAsc ? query.OrderBy(t => t.Status) : query.OrderByDescending(t => t.Status),
            "estimatedcost" => isAsc ? query.OrderBy(t => t.EstimatedCost) : query.OrderByDescending(t => t.EstimatedCost),
            "scheduleddate" => isAsc ? query.OrderBy(t => t.ScheduledDate) : query.OrderByDescending(t => t.ScheduledDate),
            "updatedat" => isAsc ? query.OrderBy(t => t.UpdatedAt) : query.OrderByDescending(t => t.UpdatedAt),
            _ => isAsc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };
    }
}
