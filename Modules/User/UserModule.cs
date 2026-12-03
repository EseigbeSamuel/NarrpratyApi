using Mapster;

namespace NarrpratyApi.Modules.User;

public static class UserModule
{
    public static IServiceCollection AddUserModule(this IServiceCollection services)
    {
        UserMapper.RegisterMappings(TypeAdapterConfig.GlobalSettings);

        services.AddScoped<UserValidator>();
        services.AddScoped<IUserService, UserService>();

        return services;
    }

    public static IEndpointRouteBuilder MapUserModule(this IEndpointRouteBuilder app)
    {
        app.MapUserEndpoints();
        return app;
    }
}
