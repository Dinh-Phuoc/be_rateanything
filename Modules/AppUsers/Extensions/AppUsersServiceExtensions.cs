namespace Modules.AppUsers.Extensions;
using Modules.AppUsers.Interfaces;

public static class AppUsersServiceExtensions
{
    public static IServiceCollection AddAppUsersModule(this IServiceCollection services)
    {
        services.AddScoped<IAppUserService, AppUserService>();

        return services;
    }
}