using NarrpratyApi.Modules.Property;
using NarrpratyApi.Modules.User;

namespace NarrpratyApi.Modules.Maintenance;

public class MaintenanceTicketModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PropertyId { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MaintenanceCategory Category { get; set; } = MaintenanceCategory.General;
    public MaintenancePriority Priority { get; set; } = MaintenancePriority.Normal;
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Open;
    public decimal EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    public DateTimeOffset? ScheduledDate { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public PropertyModel Property { get; set; } = null!;
    public PropertyUnitModel? Unit { get; set; }
    public UserModal? AssignedToUser { get; set; }
    public ICollection<MaintenanceCommentModel> Comments { get; set; } = [];
}

public class MaintenanceCommentModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TicketId { get; set; }
    public Guid? AuthorUserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public bool IsInternal { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public MaintenanceTicketModel Ticket { get; set; } = null!;
    public UserModal? AuthorUser { get; set; }
}
