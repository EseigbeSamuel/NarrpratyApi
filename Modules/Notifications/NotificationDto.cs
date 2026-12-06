namespace NarrpratyApi.Modules.Notifications;

public record NotificationResponseDto(
    Guid Id,
    Guid UserId,
    string Title,
    string Message,
    NotificationCategory Category,
    NotificationSeverity Severity,
    string? TargetSection,
    Guid? TargetEntityId,
    bool IsRead,
    DateTimeOffset? ReadAt,
    bool IsArchived,
    DateTimeOffset? ArchivedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public record CreateNotificationDto(
    Guid UserId,
    string Title,
    string Message,
    NotificationCategory Category = NotificationCategory.System,
    NotificationSeverity Severity = NotificationSeverity.Info,
    string? TargetSection = null,
    Guid? TargetEntityId = null
);

public record BroadcastNotificationDto(
    IReadOnlyList<Guid> UserIds,
    string Title,
    string Message,
    NotificationCategory Category = NotificationCategory.System,
    NotificationSeverity Severity = NotificationSeverity.Info,
    string? TargetSection = null,
    Guid? TargetEntityId = null
);

public record UpdateNotificationDto(
    string Title,
    string Message,
    NotificationCategory Category,
    NotificationSeverity Severity,
    string? TargetSection,
    Guid? TargetEntityId,
    bool IsRead,
    bool IsArchived
);

public record NotificationQueryDto(
    Guid? UserId = null,
    NotificationCategory? Category = null,
    NotificationSeverity? Severity = null,
    bool? IsRead = null,
    bool? IsArchived = false,
    string? Search = null,
    bool IncludeDeleted = false,
    string? SortOrder = "desc",
    int Page = 1,
    int PageSize = 20
);

public record UnreadCountResponseDto(int UnreadCount);

public record NotificationPreferenceDto(
    Guid UserId,
    bool EmailEnabled,
    bool PushEnabled,
    bool InAppEnabled,
    bool RentAlertsEnabled,
    bool MaintenanceAlertsEnabled,
    bool LeaseAlertsEnabled,
    bool SecurityAlertsEnabled,
    DateTimeOffset UpdatedAt
);

public record UpdateNotificationPreferenceDto(
    bool EmailEnabled,
    bool PushEnabled,
    bool InAppEnabled,
    bool RentAlertsEnabled,
    bool MaintenanceAlertsEnabled,
    bool LeaseAlertsEnabled,
    bool SecurityAlertsEnabled
);
