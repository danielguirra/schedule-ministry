namespace ApiEscala.Modules.Auth;

public static class AuthModule
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AuthSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<AuthService>();
        services.AddScoped<TokenService>();
        return services;
    }
}
