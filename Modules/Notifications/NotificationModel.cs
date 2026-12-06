using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Modules.Notifications;

public class NotificationModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationCategory Category { get; set; } = NotificationCategory.System;
    public NotificationSeverity Severity { get; set; } = NotificationSeverity.Info;
    public string? TargetSection { get; set; }
    public Guid? TargetEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public UserModal User { get; set; } = null!;
}

public class NotificationPreferenceModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public bool EmailEnabled { get; set; } = true;
    public bool PushEnabled { get; set; } = true;
    public bool InAppEnabled { get; set; } = true;
    public bool RentAlertsEnabled { get; set; } = true;
    public bool MaintenanceAlertsEnabled { get; set; } = true;
    public bool LeaseAlertsEnabled { get; set; } = true;
    public bool SecurityAlertsEnabled { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public UserModal User { get; set; } = null!;
}
