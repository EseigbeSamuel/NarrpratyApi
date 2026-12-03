namespace NarrpratyApi.Modules.User;

public record UserResponseDto(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? PortfolioName,
    string? AvatarUrl,
    UserRole Role,
    UserStatus Status,
    bool IsEmailVerified,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastLoginAt
);

public record CreateUserDto(
    string FullName,
    string Email,
    string Password,
    string? PhoneNumber = null,
    string? PortfolioName = null,
    string? AvatarUrl = null,
    UserRole Role = UserRole.PortfolioManager
);

public record UpdateUserDto(
    string FullName,
    string Email,
    string? PhoneNumber,
    string? PortfolioName,
    string? AvatarUrl,
    UserRole Role,
    UserStatus Status,
    bool IsEmailVerified
);

public record PatchUserDto(
    string? FullName = null,
    string? Email = null,
    string? PhoneNumber = null,
    string? PortfolioName = null,
    string? AvatarUrl = null,
    UserRole? Role = null,
    UserStatus? Status = null,
    bool? IsEmailVerified = null
);

public record UpdateUserStatusDto(UserStatus Status);

public record ChangePasswordDto(string CurrentPassword, string NewPassword);

public record UserQueryDto(
    string? Search = null,
    UserRole? Role = null,
    UserStatus? Status = null,
    bool? IsEmailVerified = null,
    bool IncludeDeleted = false,
    string? SortBy = "createdAt",
    string? SortOrder = "desc",
    int Page = 1,
    int PageSize = 20
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}
