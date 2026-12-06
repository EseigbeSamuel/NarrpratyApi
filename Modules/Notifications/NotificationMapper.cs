using Mapster;

namespace NarrpratyApi.Modules.Notifications;

public static class NotificationMapper
{
    public static void RegisterMappings(TypeAdapterConfig config)
    {
        config.NewConfig<NotificationModel, NotificationResponseDto>();
        config.NewConfig<NotificationPreferenceModel, NotificationPreferenceDto>();

        config.NewConfig<CreateNotificationDto, NotificationModel>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.IsRead)
            .Ignore(dest => dest.ReadAt)
            .Ignore(dest => dest.IsArchived)
            .Ignore(dest => dest.ArchivedAt)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.User)
            .Map(dest => dest.Title, src => src.Title.Trim())
            .Map(dest => dest.Message, src => src.Message.Trim())
            .Map(dest => dest.TargetSection, src => string.IsNullOrWhiteSpace(src.TargetSection) ? null : src.TargetSection.Trim());
    }

    public static NotificationResponseDto ToResponseDto(this NotificationModel notification) =>
        notification.Adapt<NotificationResponseDto>();

    public static NotificationPreferenceDto ToDto(this NotificationPreferenceModel preference) =>
        preference.Adapt<NotificationPreferenceDto>();

    public static NotificationModel ToEntity(this CreateNotificationDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = dto.Adapt<NotificationModel>();
        entity.Id = Guid.NewGuid();
        entity.CreatedAt = now;
        entity.UpdatedAt = now;
        return entity;
    }

    public static void ApplyUpdate(this NotificationModel notification, UpdateNotificationDto dto)
    {
        var now = DateTimeOffset.UtcNow;
        notification.Title = dto.Title.Trim();
        notification.Message = dto.Message.Trim();
        notification.Category = dto.Category;
        notification.Severity = dto.Severity;
        notification.TargetSection = string.IsNullOrWhiteSpace(dto.TargetSection) ? null : dto.TargetSection.Trim();
        notification.TargetEntityId = dto.TargetEntityId;

        if (dto.IsRead != notification.IsRead)
        {
            notification.IsRead = dto.IsRead;
            notification.ReadAt = dto.IsRead ? now : null;
        }

        if (dto.IsArchived != notification.IsArchived)
        {
            notification.IsArchived = dto.IsArchived;
            notification.ArchivedAt = dto.IsArchived ? now : null;
        }

        notification.UpdatedAt = now;
    }
}
