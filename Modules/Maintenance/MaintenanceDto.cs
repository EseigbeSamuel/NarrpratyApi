namespace NarrpratyApi.Modules.Maintenance;

public record MaintenanceCommentResponseDto(
    Guid Id,
    Guid TicketId,
    Guid? AuthorUserId,
    string AuthorName,
    string Comment,
    bool IsInternal,
    DateTimeOffset CreatedAt
);

public record MaintenanceTicketResponseDto(
    Guid Id,
    Guid PropertyId,
    string? PropertyName,
    Guid? UnitId,
    string? UnitNumber,
    Guid? TenantId,
    Guid? AssignedToUserId,
    string? AssignedToName,
    string Title,
    string Description,
    MaintenanceCategory Category,
    MaintenancePriority Priority,
    MaintenanceStatus Status,
    decimal EstimatedCost,
    decimal? ActualCost,
    DateTimeOffset? ScheduledDate,
    DateTimeOffset? ResolvedAt,
    string? ResolutionNotes,
    int CommentCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record MaintenanceTicketDetailResponseDto(
    Guid Id,
    Guid PropertyId,
    string? PropertyName,
    Guid? UnitId,
    string? UnitNumber,
    Guid? TenantId,
    Guid? AssignedToUserId,
    string? AssignedToName,
    string Title,
    string Description,
    MaintenanceCategory Category,
    MaintenancePriority Priority,
    MaintenanceStatus Status,
    decimal EstimatedCost,
    decimal? ActualCost,
    DateTimeOffset? ScheduledDate,
    DateTimeOffset? ResolvedAt,
    string? ResolutionNotes,
    IReadOnlyList<MaintenanceCommentResponseDto> Comments,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record CreateMaintenanceTicketDto(
    Guid PropertyId,
    string Title,
    string Description,
    MaintenanceCategory Category = MaintenanceCategory.General,
    MaintenancePriority Priority = MaintenancePriority.Normal,
    decimal EstimatedCost = 0m,
    Guid? UnitId = null,
    Guid? TenantId = null,
    Guid? AssignedToUserId = null,
    DateTimeOffset? ScheduledDate = null
);

public record UpdateMaintenanceTicketDto(
    Guid PropertyId,
    Guid? UnitId,
    Guid? TenantId,
    Guid? AssignedToUserId,
    string Title,
    string Description,
    MaintenanceCategory Category,
    MaintenancePriority Priority,
    MaintenanceStatus Status,
    decimal EstimatedCost,
    decimal? ActualCost,
    DateTimeOffset? ScheduledDate,
    string? ResolutionNotes
);

public record PatchMaintenanceTicketDto(
    string? Title = null,
    string? Description = null,
    MaintenanceCategory? Category = null,
    MaintenancePriority? Priority = null,
    MaintenanceStatus? Status = null,
    decimal? EstimatedCost = null,
    decimal? ActualCost = null,
    DateTimeOffset? ScheduledDate = null,
    string? ResolutionNotes = null
);

public record UpdateMaintenanceStatusDto(
    MaintenanceStatus Status,
    decimal? ActualCost = null,
    string? ResolutionNotes = null
);

public record AssignMaintenanceTicketDto(Guid? AssignedToUserId);

public record CreateMaintenanceCommentDto(
    string AuthorName,
    string Comment,
    Guid? AuthorUserId = null,
    bool IsInternal = false
);

public record MaintenanceQueryDto(
    Guid? PropertyId = null,
    Guid? UnitId = null,
    Guid? TenantId = null,
    Guid? AssignedToUserId = null,
    MaintenanceCategory? Category = null,
    MaintenancePriority? Priority = null,
    MaintenanceStatus? Status = null,
    string? Search = null,
    bool IncludeDeleted = false,
    string? SortBy = "createdAt",
    string? SortOrder = "desc",
    int Page = 1,
    int PageSize = 20
);

public record MaintenanceSummaryDto(
    int OpenCount,
    int InProgressCount,
    int ResolvedCount,
    int CancelledCount,
    int UrgentCount,
    decimal TotalEstimatedCost,
    decimal TotalActualCost
);
