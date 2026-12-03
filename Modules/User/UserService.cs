using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Common;
using NarrpratyApi.Data;

namespace NarrpratyApi.Modules.User;

public class UserService(AppDbContext db) : IUserService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public async Task<PagedResult<UserResponseDto>> GetUsersAsync(UserQueryDto query, CancellationToken ct = default)
    {
        IQueryable<UserModal> usersQuery = db.Users.AsNoTracking();

        if (query.IncludeDeleted)
            usersQuery = usersQuery.IgnoreQueryFilters();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            usersQuery = usersQuery.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.PortfolioName != null && u.PortfolioName.ToLower().Contains(term)));
        }

        if (query.Role.HasValue)
            usersQuery = usersQuery.Where(u => u.Role == query.Role.Value);

        if (query.Status.HasValue)
            usersQuery = usersQuery.Where(u => u.Status == query.Status.Value);

        if (query.IsEmailVerified.HasValue)
            usersQuery = usersQuery.Where(u => u.IsEmailVerified == query.IsEmailVerified.Value);

        usersQuery = ApplySorting(usersQuery, query.SortBy, query.SortOrder);

        var totalCount = await usersQuery.CountAsync(ct);

        var items = await usersQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => u.ToResponseDto())
            .ToListAsync(ct);

        return new PagedResult<UserResponseDto>(items, totalCount, query.Page, query.PageSize);
    }

    public async Task<UserResponseDto?> GetUserByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default)
    {
        IQueryable<UserModal> query = db.Users.AsNoTracking();
        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        var user = await query.FirstOrDefaultAsync(u => u.Id == id, ct);
        return user?.ToResponseDto();
    }

    public async Task<UserResponseDto?> GetUserByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        return user?.ToResponseDto();
    }

    public async Task<ServiceResult<UserResponseDto>> CreateUserAsync(CreateUserDto dto, CancellationToken ct = default)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var emailExists = await db.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == normalizedEmail, ct);

        if (emailExists)
            return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status409Conflict, $"A user with email '{normalizedEmail}' already exists.");

        var passwordHash = HashPassword(dto.Password);
        var entity = dto.ToEntity(passwordHash);

        db.Users.Add(entity);
        await db.SaveChangesAsync(ct);

        return ServiceResult<UserResponseDto>.Created(entity.ToResponseDto());
    }

    public async Task<ServiceResult<UserResponseDto>> UpdateUserAsync(Guid id, UpdateUserDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status404NotFound, $"User '{id}' was not found.");

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        if (!string.Equals(user.Email, normalizedEmail, StringComparison.Ordinal))
        {
            var emailExists = await db.Users
                .IgnoreQueryFilters()
                .AnyAsync(u => u.Email == normalizedEmail && u.Id != id, ct);

            if (emailExists)
                return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status409Conflict, $"A user with email '{normalizedEmail}' already exists.");
        }

        user.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<UserResponseDto>.Ok(user.ToResponseDto());
    }
    

    public async Task<ServiceResult<UserResponseDto>> PatchUserAsync(Guid id, PatchUserDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status404NotFound, $"User '{id}' was not found.");

        if (dto.Email is not null)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            if (!string.Equals(user.Email, normalizedEmail, StringComparison.Ordinal))
            {
                var emailExists = await db.Users
                    .IgnoreQueryFilters()
                    .AnyAsync(u => u.Email == normalizedEmail && u.Id != id, ct);

                if (emailExists)
                    return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status409Conflict, $"A user with email '{normalizedEmail}' already exists.");
            }
        }

        user.ApplyPatch(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<UserResponseDto>.Ok(user.ToResponseDto());
    }

    public async Task<ServiceResult<UserResponseDto>> UpdateUserStatusAsync(Guid id, UserStatus status, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status404NotFound, $"User '{id}' was not found.");

        user.Status = status;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<UserResponseDto>.Ok(user.ToResponseDto());
    }

    public async Task<ServiceResult> ChangeUserPasswordAsync(Guid id, ChangePasswordDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"User '{id}' was not found.");

        if (!VerifyPassword(dto.CurrentPassword, user.PasswordHash))
            return ServiceResult.Fail(StatusCodes.Status400BadRequest, "Current password is incorrect.");

        user.PasswordHash = HashPassword(dto.NewPassword);
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult> DeleteUserAsync(Guid id, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<UserModal> query = db.Users;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var user = await query.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"User '{id}' was not found.");

        if (permanent)
        {
            db.Users.Remove(user);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            user.IsDeleted = true;
            user.DeletedAt = now;
            user.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<UserResponseDto>> RestoreUserAsync(Guid id, CancellationToken ct = default)
    {
        var user = await db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        if (user is null)
            return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status404NotFound, $"User '{id}' was not found.");

        if (!user.IsDeleted)
            return ServiceResult<UserResponseDto>.Fail(StatusCodes.Status409Conflict, $"User '{id}' is not deleted.");

        user.IsDeleted = false;
        user.DeletedAt = null;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<UserResponseDto>.Ok(user.ToResponseDto());
    }

    private static IQueryable<UserModal> ApplySorting(IQueryable<UserModal> query, string? sortBy, string? sortOrder)
    {
        var isAsc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "fullname" => isAsc ? query.OrderBy(u => u.FullName) : query.OrderByDescending(u => u.FullName),
            "email" => isAsc ? query.OrderBy(u => u.Email) : query.OrderByDescending(u => u.Email),
            "role" => isAsc ? query.OrderBy(u => u.Role) : query.OrderByDescending(u => u.Role),
            "status" => isAsc ? query.OrderBy(u => u.Status) : query.OrderByDescending(u => u.Status),
            "updatedat" => isAsc ? query.OrderBy(u => u.UpdatedAt) : query.OrderByDescending(u => u.UpdatedAt),
            _ => isAsc ? query.OrderBy(u => u.CreatedAt) : query.OrderByDescending(u => u.CreatedAt)
        };
    }

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2)
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[0]);
            var expectedHash = Convert.FromBase64String(parts[1]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
