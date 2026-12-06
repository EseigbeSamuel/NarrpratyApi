using Mapster;

namespace NarrpratyApi.Modules.Finance;

public static class FinanceModule
{
    public static IServiceCollection AddFinanceModule(this IServiceCollection services)
    {
        FinanceMapper.RegisterMappings(TypeAdapterConfig.GlobalSettings);

        services.AddScoped<FinanceValidator>();
        services.AddScoped<IFinanceService, FinanceService>();

        return services;
    }

    public static IEndpointRouteBuilder MapFinanceModule(this IEndpointRouteBuilder app)
    {
        app.MapFinanceEndpoints();
        return app;
    }
}
