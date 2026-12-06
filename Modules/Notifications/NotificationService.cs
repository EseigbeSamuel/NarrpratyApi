using Microsoft.EntityFrameworkCore;
using NarrpratyApi.Common;
using NarrpratyApi.Data;

namespace NarrpratyApi.Modules.Notifications;

public class NotificationService(AppDbContext db, ILogger<NotificationService> logger) : INotificationService
{
    public async Task<PagedResult<NotificationResponseDto>> GetNotificationsAsync(NotificationQueryDto query, CancellationToken ct = default)
    {
        IQueryable<NotificationModel> notificationsQuery = db.Notifications.AsNoTracking();

        if (query.IncludeDeleted)
            notificationsQuery = notificationsQuery.IgnoreQueryFilters();

        if (query.UserId.HasValue)
            notificationsQuery = notificationsQuery.Where(n => n.UserId == query.UserId.Value);

        if (query.Category.HasValue)
            notificationsQuery = notificationsQuery.Where(n => n.Category == query.Category.Value);

        if (query.Severity.HasValue)
            notificationsQuery = notificationsQuery.Where(n => n.Severity == query.Severity.Value);

        if (query.IsRead.HasValue)
            notificationsQuery = notificationsQuery.Where(n => n.IsRead == query.IsRead.Value);

        if (query.IsArchived.HasValue)
            notificationsQuery = notificationsQuery.Where(n => n.IsArchived == query.IsArchived.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            notificationsQuery = notificationsQuery.Where(n =>
                n.Title.ToLower().Contains(term) ||
                n.Message.ToLower().Contains(term));
        }

        var isAsc = string.Equals(query.SortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        notificationsQuery = isAsc
            ? notificationsQuery.OrderBy(n => n.CreatedAt)
            : notificationsQuery.OrderByDescending(n => n.CreatedAt);

        var totalCount = await notificationsQuery.CountAsync(ct);
        var items = await notificationsQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(n => n.ToResponseDto())
            .ToListAsync(ct);

        return new PagedResult<NotificationResponseDto>(items, totalCount, query.Page, query.PageSize);
    }

    public async Task<NotificationResponseDto?> GetNotificationByIdAsync(Guid id, bool includeDeleted = false, CancellationToken ct = default)
    {
        IQueryable<NotificationModel> query = db.Notifications.AsNoTracking();
        if (includeDeleted)
            query = query.IgnoreQueryFilters();

        var notification = await query.FirstOrDefaultAsync(n => n.Id == id, ct);
        return notification?.ToResponseDto();
    }

    public async Task<UnreadCountResponseDto> GetUnreadNotificationCountAsync(Guid userId, CancellationToken ct = default)
    {
        var count = await db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead && !n.IsArchived, ct);

        return new UnreadCountResponseDto(count);
    }

    public async Task<ServiceResult<NotificationResponseDto>> CreateNotificationAsync(CreateNotificationDto dto, CancellationToken ct = default)
    {
        var userExists = await db.Users.AnyAsync(u => u.Id == dto.UserId, ct);
        if (!userExists)
            return ServiceResult<NotificationResponseDto>.Fail(StatusCodes.Status400BadRequest, $"User '{dto.UserId}' does not exist.");

        var entity = dto.ToEntity();
        db.Notifications.Add(entity);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created notification {NotificationId} for user {UserId} in category {Category}", entity.Id, entity.UserId, entity.Category);
        return ServiceResult<NotificationResponseDto>.Created(entity.ToResponseDto());
    }

    public async Task<ServiceResult<IReadOnlyList<NotificationResponseDto>>> BroadcastNotificationsAsync(
        BroadcastNotificationDto dto,
        CancellationToken ct = default)
    {
        var distinctUserIds = dto.UserIds.Distinct().ToList();
        var validUserIds = await db.Users
            .Where(u => distinctUserIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(ct);

        if (validUserIds.Count == 0)
            return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Fail(StatusCodes.Status400BadRequest, "None of the specified UserIds exist.");

        var now = DateTimeOffset.UtcNow;
        var entities = validUserIds.Select(userId => new NotificationModel
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = dto.Title.Trim(),
            Message = dto.Message.Trim(),
            Category = dto.Category,
            Severity = dto.Severity,
            TargetSection = string.IsNullOrWhiteSpace(dto.TargetSection) ? null : dto.TargetSection.Trim(),
            TargetEntityId = dto.TargetEntityId,
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        db.Notifications.AddRange(entities);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Broadcasted notification to {Count} users in category {Category}", entities.Count, dto.Category);
        return ServiceResult<IReadOnlyList<NotificationResponseDto>>.Created(entities.Select(e => e.ToResponseDto()).ToList());
    }

    public async Task<ServiceResult<NotificationResponseDto>> UpdateNotificationAsync(Guid id, UpdateNotificationDto dto, CancellationToken ct = default)
    {
        var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (notification is null)
            return ServiceResult<NotificationResponseDto>.Fail(StatusCodes.Status404NotFound, $"Notification '{id}' was not found.");

        notification.ApplyUpdate(dto);
        await db.SaveChangesAsync(ct);

        return ServiceResult<NotificationResponseDto>.Ok(notification.ToResponseDto());
    }

    public async Task<ServiceResult<NotificationResponseDto>> MarkNotificationReadAsync(Guid id, bool isRead = true, CancellationToken ct = default)
    {
        var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (notification is null)
            return ServiceResult<NotificationResponseDto>.Fail(StatusCodes.Status404NotFound, $"Notification '{id}' was not found.");

        var now = DateTimeOffset.UtcNow;
        notification.IsRead = isRead;
        notification.ReadAt = isRead ? now : null;
        notification.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        return ServiceResult<NotificationResponseDto>.Ok(notification.ToResponseDto());
    }

    public async Task<ServiceResult<int>> MarkAllNotificationsReadAsync(Guid userId, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var unread = await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        foreach (var notification in unread)
        {
            notification.IsRead = true;
            notification.ReadAt = now;
            notification.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult<int>.Ok(unread.Count);
    }

    public async Task<ServiceResult<NotificationResponseDto>> ArchiveNotificationAsync(Guid id, bool isArchived = true, CancellationToken ct = default)
    {
        var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (notification is null)
            return ServiceResult<NotificationResponseDto>.Fail(StatusCodes.Status404NotFound, $"Notification '{id}' was not found.");

        var now = DateTimeOffset.UtcNow;
        notification.IsArchived = isArchived;
        notification.ArchivedAt = isArchived ? now : null;
        notification.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        return ServiceResult<NotificationResponseDto>.Ok(notification.ToResponseDto());
    }

    public async Task<ServiceResult> DeleteNotificationAsync(Guid id, bool permanent = false, CancellationToken ct = default)
    {
        IQueryable<NotificationModel> query = db.Notifications;
        if (permanent)
            query = query.IgnoreQueryFilters();

        var notification = await query.FirstOrDefaultAsync(n => n.Id == id, ct);
        if (notification is null)
            return ServiceResult.Fail(StatusCodes.Status404NotFound, $"Notification '{id}' was not found.");

        if (permanent)
        {
            db.Notifications.Remove(notification);
        }
        else
        {
            var now = DateTimeOffset.UtcNow;
            notification.IsDeleted = true;
            notification.DeletedAt = now;
            notification.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult<NotificationResponseDto>> RestoreNotificationAsync(Guid id, CancellationToken ct = default)
    {
        var notification = await db.Notifications
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(n => n.Id == id, ct);

        if (notification is null)
            return ServiceResult<NotificationResponseDto>.Fail(StatusCodes.Status404NotFound, $"Notification '{id}' was not found.");

        if (!notification.IsDeleted)
            return ServiceResult<NotificationResponseDto>.Fail(StatusCodes.Status409Conflict, $"Notification '{id}' is not deleted.");

        notification.IsDeleted = false;
        notification.DeletedAt = null;
        notification.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return ServiceResult<NotificationResponseDto>.Ok(notification.ToResponseDto());
    }

    public async Task<ServiceResult<NotificationPreferenceDto>> GetNotificationPreferencesAsync(Guid userId, CancellationToken ct = default)
    {
        var userExists = await db.Users.AnyAsync(u => u.Id == userId, ct);
        if (!userExists)
            return ServiceResult<NotificationPreferenceDto>.Fail(StatusCodes.Status404NotFound, $"User '{userId}' was not found.");

        var pref = await db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (pref is null)
        {
            pref = new NotificationPreferenceModel
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.NotificationPreferences.Add(pref);
            await db.SaveChangesAsync(ct);
        }

        return ServiceResult<NotificationPreferenceDto>.Ok(pref.ToDto());
    }

    public async Task<ServiceResult<NotificationPreferenceDto>> UpdateNotificationPreferencesAsync(
        Guid userId,
        UpdateNotificationPreferenceDto dto,
        CancellationToken ct = default)
    {
        var userExists = await db.Users.AnyAsync(u => u.Id == userId, ct);
        if (!userExists)
            return ServiceResult<NotificationPreferenceDto>.Fail(StatusCodes.Status404NotFound, $"User '{userId}' was not found.");

        var pref = await db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        var now = DateTimeOffset.UtcNow;

        if (pref is null)
        {
            pref = new NotificationPreferenceModel
            {
                Id = Guid.NewGuid(),
                UserId = userId
            };
            db.NotificationPreferences.Add(pref);
        }

        pref.EmailEnabled = dto.EmailEnabled;
        pref.PushEnabled = dto.PushEnabled;
        pref.InAppEnabled = dto.InAppEnabled;
        pref.RentAlertsEnabled = dto.RentAlertsEnabled;
        pref.MaintenanceAlertsEnabled = dto.MaintenanceAlertsEnabled;
        pref.LeaseAlertsEnabled = dto.LeaseAlertsEnabled;
        pref.SecurityAlertsEnabled = dto.SecurityAlertsEnabled;
        pref.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        return ServiceResult<NotificationPreferenceDto>.Ok(pref.ToDto());
    }
}
