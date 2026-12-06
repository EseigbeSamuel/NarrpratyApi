using Microsoft.AspNetCore.Authentication;

namespace NarrpratyApi.Modules.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));

        services.AddSingleton<IAuthCryptoService, AuthCryptoService>();
        services.AddScoped<AuthValidator>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddAuthentication(PostQuantumBearerAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, PostQuantumBearerAuthenticationHandler>(
                PostQuantumBearerAuthenticationHandler.SchemeName,
                _ => { });

        services.AddAuthorization();

        return services;
    }

    public static IEndpointRouteBuilder MapAuthModule(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        return app;
    }
}
