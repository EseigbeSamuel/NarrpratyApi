using Mapster;

namespace NarrpratyApi.Modules.Property;

public static class PropertyModule
{
    public static IServiceCollection AddPropertyModule(this IServiceCollection services)
    {
        PropertyMapper.RegisterMappings(TypeAdapterConfig.GlobalSettings);

        services.AddScoped<PropertyValidator>();
        services.AddScoped<IPropertyService, PropertyService>();

        return services;
    }

    public static IEndpointRouteBuilder MapPropertyModule(this IEndpointRouteBuilder app)
    {
        app.MapPropertyEndpoints();
        return app;
    }
}
