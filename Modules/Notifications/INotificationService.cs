using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Notifications;

public interface INotificationService
{
    Task<PagedResult<NotificationResponseDto>> GetNotificationsAsync(NotificationQueryDto query, CancellationToken ct = default);
    Task<NotificationResponseDto?> GetNotificationByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default);
    Task<UnreadCountResponseDto> GetUnreadNotificationCountAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<NotificationResponseDto>> CreateNotificationAsync(CreateNotificationDto dto, CancellationToken ct = default);
    Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> BroadcastNotificationsAsync(BroadcastNotificationDto dto, CancellationToken ct = default);
    Task<ServiceResult<NotificationResponseDto>> UpdateNotificationAsync(Guid id, UpdateNotificationDto dto, CancellationToken ct = default);
    Task<ServiceResult<NotificationResponseDto>> MarkNotificationReadAsync(Guid id, bool isRead = true, CancellationToken ct = default);
    Task<ServiceResult<int>> MarkAllNotificationsReadAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<NotificationResponseDto>> ArchiveNotificationAsync(Guid id, bool isArchived = true, CancellationToken ct = default);
    Task<ServiceResult> DeleteNotificationAsync(Guid id, bool permanent = false, CancellationToken ct = default);
    Task<ServiceResult<NotificationResponseDto>> RestoreNotificationAsync(Guid id, CancellationToken ct = default);

    Task<ServiceResult<NotificationPreferenceDto>> GetNotificationPreferencesAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<NotificationPreferenceDto>> UpdateNotificationPreferencesAsync(Guid userId, UpdateNotificationPreferenceDto dto, CancellationToken ct = default);
}
