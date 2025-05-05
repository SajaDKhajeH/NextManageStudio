namespace Studio.Api;

public static class ConfigureServices
{
    public static IServiceCollection RegisterApiServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        return services;
    }
}