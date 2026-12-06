using Mapster;

namespace NarrpratyApi.Modules.Maintenance;

public static class MaintenanceMapper
{
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        config.NewConfig<MaintenanceCommentModel, MaintenanceCommentResponseDto>();

        config.NewConfig<CreateMaintenanceTicketDto, MaintenanceTicketModel>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Status)
            .Ignore(dest => dest.ActualCost)
            .Ignore(dest => dest.ResolvedAt)
            .Ignore(dest => dest.ResolutionNotes)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Property)
            .Ignore(dest => dest.Unit)
            .Ignore(dest => dest.AssignedToUser)
            .Ignore(dest => dest.Comments)
            .Map(dest => dest.Title, src => src.Title.Trim())
            .Map(dest => dest.Description, src => src.Description.Trim());
    }

    public static MaintenanceCommentResponseDto ToResponseDto(this MaintenanceCommentModel comment) =>
        comment.Adapt<MaintenanceCommentResponseDto>();

    public static MaintenanceTicketResponseDto ToResponseDto(this MaintenanceTicketModel ticket) =>
        new(
            ticket.Id,
            ticket.PropertyId,
            ticket.Property?.Name,
            ticket.UnitId,
            ticket.Unit?.UnitNumber,
            ticket.TenantId,
            ticket.AssignedToUserId,
            ticket.AssignedToUser?.FullName,
            ticket.Title,
            ticket.Description,
            ticket.Category,
            ticket.Priority,
            ticket.Status,
            ticket.EstimatedCost,
            ticket.ActualCost,
            ticket.ScheduledDate,
            ticket.ResolvedAt,
            ticket.ResolutionNotes,
            ticket.Comments.Count,
            ticket.CreatedAt,
            ticket.UpdatedAt
        );

    public static MaintenanceTicketDetailResponseDto ToDetailResponseDto(this MaintenanceTicketModel ticket) =>
        new(
            ticket.Id,
            ticket.PropertyId,
            ticket.Property?.Name,
            ticket.UnitId,
            ticket.Unit?.UnitNumber,
            ticket.TenantId,
            ticket.AssignedToUserId,
            ticket.AssignedToUser?.FullName,
            ticket.Title,
            ticket.Description,
            ticket.Category,
            ticket.Priority,
            ticket.Status,
            ticket.EstimatedCost,
            ticket.ActualCost,
            ticket.ScheduledDate,
            ticket.ResolvedAt,
            ticket.ResolutionNotes,
            ticket.Comments.OrderBy(c => c.CreatedAt).Select(c => c.ToResponseDto()).ToList(),
            ticket.CreatedAt,
            ticket.UpdatedAt
        );

    public static MaintenanceTicketModel ToEntity(this CreateMaintenanceTicketDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<MaintenanceTicketModel>();
        entity.Id = Guid.NewGuid();
        entity.Status = MaintenanceStatus.Open;
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static void ApplyUpdate(this MaintenanceTicketModel ticket, UpdateMaintenanceTicketDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        ticket.PropertyId = dto.PropertyId;
        ticket.UnitId = dto.UnitId;
        ticket.TenantId = dto.TenantId;
        ticket.AssignedToUserId = dto.AssignedToUserId;
        ticket.Title = dto.Title.Trim();
        ticket.Description = dto.Description.Trim();
        ticket.Category = dto.Category;
        ticket.Priority = dto.Priority;
        ticket.Status = dto.Status;
        ticket.EstimatedCost = dto.EstimatedCost;
        ticket.ActualCost = dto.ActualCost;
        ticket.ScheduledDate = dto.ScheduledDate;
        ticket.ResolutionNotes = string.IsNullOrWhiteSpace(dto.ResolutionNotes) ? null : dto.ResolutionNotes.Trim();
        ticket.ResolvedAt = dto.Status == MaintenanceStatus.Resolved ? (ticket.ResolvedAt ?? now) : null;
        ticket.UpdatedAt = now;
    }

    public static void ApplyPatch(this MaintenanceTicketModel ticket, PatchMaintenanceTicketDto dto)
    {
        var now = DateTimeOffset.UtcNow;

        if (dto.Title is not null)
            ticket.Title = dto.Title.Trim();

        if (dto.Description is not null)
            ticket.Description = dto.Description.Trim();

        if (dto.Category.HasValue)
            ticket.Category = dto.Category.Value;

        if (dto.Priority.HasValue)
            ticket.Priority = dto.Priority.Value;

        if (dto.Status.HasValue)
        {
            ticket.Status = dto.Status.Value;
            ticket.ResolvedAt = dto.Status.Value == MaintenanceStatus.Resolved ? (ticket.ResolvedAt ?? now) : null;
        }

        if (dto.EstimatedCost.HasValue)
            ticket.EstimatedCost = dto.EstimatedCost.Value;

        if (dto.ActualCost.HasValue)
            ticket.ActualCost = dto.ActualCost.Value;

        if (dto.ScheduledDate.HasValue)
            ticket.ScheduledDate = dto.ScheduledDate.Value;

        if (dto.ResolutionNotes is not null)
            ticket.ResolutionNotes = string.IsNullOrWhiteSpace(dto.ResolutionNotes) ? null : dto.ResolutionNotes.Trim();

        ticket.UpdatedAt = now;
    }
}
