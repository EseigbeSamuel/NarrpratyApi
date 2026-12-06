using Mapster;

namespace NarrpratyApi.Modules.Maintenance;

public static class MaintenanceModule
{
    public static IServiceCollection AddMaintenanceModule(this IServiceCollection services)
    {
        MaintenanceMapper.RegisterMappings(TypeAdapterConfig.GlobalSettings);

        services.AddScoped<MaintenanceValidator>();
        services.AddScoped<IMaintenanceService, MaintenanceService>();

        return services;
    }

    public static IEndpointRouteBuilder MapMaintenanceModule(this IEndpointRouteBuilder app)
    {
        app.MapMaintenanceEndpoints();
        return app;
    }
}
