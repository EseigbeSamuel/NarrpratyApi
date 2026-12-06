using Mapster;

namespace NarrpratyApi.Modules.Notifications;

public static class NotificationModule
{
    public static IServiceCollection AddNotificationModule(this IServiceCollection services)
    {
        NotificationMapper.RegisterMappings(TypeAdapterConfig.GlobalSettings);

        services.AddScoped<NotificationValidator>();
        services.AddScoped<INotificationService, NotificationService>();

        return services;
    }

    public static IEndpointRouteBuilder MapNotificationModule(this IEndpointRouteBuilder app)
    {
        app.MapNotificationEndpoints();
        return app;
    }
}
