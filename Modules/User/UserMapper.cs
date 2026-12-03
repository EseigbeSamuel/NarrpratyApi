using Mapster;

namespace NarrpratyApi.Modules.User;

public static class UserMapper
{
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        config.NewConfig<UserModal, UserResponseDto>();

        config.NewConfig<CreateUserDto, UserModal>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.PasswordHash)
            .Ignore(dest => dest.Status)
            .Ignore(dest => dest.IsEmailVerified)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.LastLoginAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Map(dest => dest.FullName, src => src.FullName.Trim())
            .Map(dest => dest.Email, src => src.Email.Trim().ToLowerInvariant())
            .Map(dest => dest.PhoneNumber, src => string.IsNullOrWhiteSpace(src.PhoneNumber) ? null : src.PhoneNumber.Trim())
            .Map(dest => dest.PortfolioName, src => string.IsNullOrWhiteSpace(src.PortfolioName) ? null : src.PortfolioName.Trim())
            .Map(dest => dest.AvatarUrl, src => string.IsNullOrWhiteSpace(src.AvatarUrl) ? null : src.AvatarUrl.Trim());
    }

    public static UserResponseDto ToResponseDto(this UserModal user) =>
        user.Adapt<UserResponseDto>();

    public static UserModal ToEntity(this CreateUserDto dto, string passwordHash)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<UserModal>();
        entity.Id = Guid.NewGuid();
        entity.PasswordHash = passwordHash;
        entity.Status = UserStatus.Active;
        entity.IsEmailVerified = false;
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static void ApplyUpdate(this UserModal user, UpdateUserDto dto)
    {
        user.FullName = dto.FullName.Trim();
        user.Email = dto.Email.Trim().ToLowerInvariant();
        user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
        user.PortfolioName = string.IsNullOrWhiteSpace(dto.PortfolioName) ? null : dto.PortfolioName.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(dto.AvatarUrl) ? null : dto.AvatarUrl.Trim();
        user.Role = dto.Role;
        user.Status = dto.Status;
        user.IsEmailVerified = dto.IsEmailVerified;
        user.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static void ApplyPatch(this UserModal user, PatchUserDto dto)
    {
        if (dto.FullName is not null)
            user.FullName = dto.FullName.Trim();

        if (dto.Email is not null)
            user.Email = dto.Email.Trim().ToLowerInvariant();

        if (dto.PhoneNumber is not null)
            user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();

        if (dto.PortfolioName is not null)
            user.PortfolioName = string.IsNullOrWhiteSpace(dto.PortfolioName) ? null : dto.PortfolioName.Trim();

        if (dto.AvatarUrl is not null)
            user.AvatarUrl = string.IsNullOrWhiteSpace(dto.AvatarUrl) ? null : dto.AvatarUrl.Trim();

        if (dto.Role.HasValue)
            user.Role = dto.Role.Value;

        if (dto.Status.HasValue)
            user.Status = dto.Status.Value;

        if (dto.IsEmailVerified.HasValue)
            user.IsEmailVerified = dto.IsEmailVerified.Value;

        user.UpdatedAt = DateTimeOffset.UtcNow;
    }
}
