using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.User;

public interface IUserService
{
    Task<PagedResult<UserResponseDto>> GetUsersAsync(UserQueryDto query, CancellationToken ct = default);
    Task<UserResponseDto?> GetUserByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<UserResponseDto?> GetUserByEmailAsync(string email, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> CreateUserAsync(CreateUserDto dto, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> UpdateUserAsync(Guid id, UpdateUserDto dto, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> PatchUserAsync(Guid id, PatchUserDto dto, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> UpdateUserStatusAsync(Guid id, UserStatus status, CancellationToken ct = default);
    Task<ServiceResult> ChangeUserPasswordAsync(Guid id, ChangePasswordDto dto, CancellationToken ct = default);
    Task<ServiceResult> DeleteUserAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<UserResponseDto>> RestoreUserAsync(Guid id, CancellationToken ct = default);
}
