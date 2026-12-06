namespace NarrpratyApi.Modules.Maintenance;

public enum MaintenancePriority
{
    Urgent = 0,
    High = 1,
    Normal = 2,
    Low = 3
}

public enum MaintenanceStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2,
    Cancelled = 3
}

public enum MaintenanceCategory
{
    General = 0,
    Plumbing = 1,
    Electrical = 2,
    Hvac = 3,
    Appliance = 4,
    Structural = 5,
    PestControl = 6,
    Landscaping = 7,
    Security = 8,
    Other = 9
}
