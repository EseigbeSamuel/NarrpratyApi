namespace NarrpratyApi.Modules.User;

public record ServiceResult(bool IsSuccess, int StatusCode, string? Error = null)
{
    public static ServiceResult Ok() => new(true, StatusCodes.Status200OK);
    public static ServiceResult NoContent() => new(true, StatusCodes.Status204NoContent);
    public static ServiceResult Fail(int statusCode, string error) => new(false, statusCode, error);
}

public record ServiceResult<T>(bool IsSuccess, int StatusCode, T? Data = default, string? Error = null)
{
    public static ServiceResult<T> Ok(T data) => new(true, StatusCodes.Status200OK, data);
    public static ServiceResult<T> Created(T data) => new(true, StatusCodes.Status201Created, data);
    public static ServiceResult<T> Fail(int statusCode, string error) => new(false, statusCode, default, error);
}

public interface IUserService
{
    Task<PagedResult<UserResponseDto>> GetAllAsync(UserQueryDto query, CancellationToken ct = default);
    Task<UserResponseDto?> GetByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<UserResponseDto?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> CreateAsync(CreateUserDto dto, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> UpdateAsync(Guid id, UpdateUserDto dto, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> PatchAsync(Guid id, PatchUserDto dto, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> UpdateStatusAsync(Guid id, UserStatus status, CancellationToken ct = default);
    Task<ServiceResult> ChangePasswordAsync(Guid id, ChangePasswordDto dto, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> RestoreAsync(Guid id, CancellationToken ct = default);
}
