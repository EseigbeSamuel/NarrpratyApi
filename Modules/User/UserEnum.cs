namespace NarrpratyApi.Modules.User;

public enum UserRole
{
    PortfolioManager = 0,
    PropertyManager = 1,
    Owner = 2,
    Tenant = 3,
    Admin = 4
}

public enum UserStatus
{
    Inactive = 0,
    Active = 1,
    Suspended = 2,
    PendingVerification = 3
}
