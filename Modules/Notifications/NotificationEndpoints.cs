using Microsoft.AspNetCore.Mvc;
using NarrpratyApi.Common;

namespace NarrpratyApi.Modules.Notifications;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications")
            .WithTags("Notifications");

        group.MapGet("/", GetNotificationsAsync)
            .WithName("GetNotifications")
            .WithSummary("Get paginated list of notifications with filtering")
            .Produces<PagedResult<NotificationResponseDto>>()
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetNotificationByIdAsync)
            .WithName("GetNotificationById")
            .WithSummary("Get a single notification by ID")
            .Produces<NotificationResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/users/{userId:guid}/unread-count", GetUnreadCountAsync)
            .WithName("GetUnreadNotificationCount")
            .WithSummary("Get unread notification count for a user")
            .Produces<UnreadCountResponseDto>();

        group.MapPost("/", CreateNotificationAsync)
            .WithName("CreateNotification")
            .WithSummary("Create a notification for a user")
            .Produces<NotificationResponseDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/broadcast", BroadcastNotificationsAsync)
            .WithName("BroadcastNotifications")
            .WithSummary("Broadcast a notification to multiple users")
            .Produces<IReadOnlyList<NotificationResponseDto>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPut("/{id:guid}", UpdateNotificationAsync)
            .WithName("UpdateNotification")
            .WithSummary("Update an existing notification")
            .Produces<NotificationResponseDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/read", MarkNotificationReadAsync)
            .WithName("MarkNotificationRead")
            .WithSummary("Mark a notification as read or unread")
            .Produces<NotificationResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/users/{userId:guid}/mark-all-read", MarkAllNotificationsReadAsync)
            .WithName("MarkAllNotificationsRead")
            .WithSummary("Mark all notifications as read for a user")
            .Produces<int>();

        group.MapPatch("/{id:guid}/archive", ArchiveNotificationAsync)
            .WithName("ArchiveNotification")
            .WithSummary("Archive or unarchive a notification")
            .Produces<NotificationResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteNotificationAsync)
            .WithName("DeleteNotification")
            .WithSummary("Soft-delete a notification, or permanently delete when permanent=true")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/restore", RestoreNotificationAsync)
            .WithName("RestoreNotification")
            .WithSummary("Restore a soft-deleted notification")
            .Produces<NotificationResponseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // Notification Preferences
        group.MapGet("/users/{userId:guid}/preferences", GetNotificationPreferencesAsync)
            .WithName("GetNotificationPreferences")
            .WithSummary("Get notification preferences for a user")
            .Produces<NotificationPreferenceDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/users/{userId:guid}/preferences", UpdateNotificationPreferencesAsync)
            .WithName("UpdateNotificationPreferences")
            .WithSummary("Update notification preferences for a user")
            .Produces<NotificationPreferenceDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GetNotificationsAsync(
        [AsParameters] NotificationQueryDto query,
        NotificationValidator validator,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var errors = validator.ValidateQuery(query);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await notificationService.GetNotificationsAsync(query, ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetNotificationByIdAsync(
        Guid id,
        [FromQuery] bool includeDeleted,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var notification = await notificationService.GetNotificationByIdAsync(id, includeDeleted, ct);
        return notification is not null
            ? Results.Ok(notification)
            : Results.Problem(detail: $"Notification '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetUnreadCountAsync(
        Guid userId,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var count = await notificationService.GetUnreadNotificationCountAsync(userId, ct);
        return Results.Ok(count);
    }

    private static async Task<IResult> CreateNotificationAsync(
        CreateNotificationDto dto,
        NotificationValidator validator,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var errors = validator.ValidateCreate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await notificationService.CreateNotificationAsync(dto, ct);
        return result.IsSuccess
            ? Results.CreatedAtRoute("GetNotificationById", new { id = result.Data!.Id }, result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> BroadcastNotificationsAsync(
        BroadcastNotificationDto dto,
        NotificationValidator validator,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var errors = validator.ValidateBroadcast(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await notificationService.BroadcastNotificationsAsync(dto, ct);
        return result.IsSuccess
            ? Results.Created("/api/notifications", result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateNotificationAsync(
        Guid id,
        UpdateNotificationDto dto,
        NotificationValidator validator,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var errors = validator.ValidateUpdate(dto);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var result = await notificationService.UpdateNotificationAsync(id, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> MarkNotificationReadAsync(
        Guid id,
        [FromQuery] bool isRead,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.MarkNotificationReadAsync(id, isRead, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> MarkAllNotificationsReadAsync(
        Guid userId,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.MarkAllNotificationsReadAsync(userId, ct);
        return Results.Ok(new { markedRead = result.Data });
    }

    private static async Task<IResult> ArchiveNotificationAsync(
        Guid id,
        [FromQuery] bool isArchived,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.ArchiveNotificationAsync(id, isArchived, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> DeleteNotificationAsync(
        Guid id,
        [FromQuery] bool permanent,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.DeleteNotificationAsync(id, permanent, ct);
        return result.IsSuccess
            ? Results.NoContent()
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> RestoreNotificationAsync(
        Guid id,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.RestoreNotificationAsync(id, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> GetNotificationPreferencesAsync(
        Guid userId,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.GetNotificationPreferencesAsync(userId, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static async Task<IResult> UpdateNotificationPreferencesAsync(
        Guid userId,
        UpdateNotificationPreferenceDto dto,
        INotificationService notificationService,
        CancellationToken ct)
    {
        var result = await notificationService.UpdateNotificationPreferencesAsync(userId, dto, ct);
        return result.IsSuccess
            ? Results.Ok(result.Data)
            : ToProblemResult(result.StatusCode, result.Error);
    }

    private static IResult ToProblemResult(int statusCode, string? error) =>
        Results.Problem(detail: error ?? "An error occurred.", statusCode: statusCode);
}
