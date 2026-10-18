using Modules.AppUsers.Interfaces;
using Modules.AppUsers.Services;

namespace Modules.AppUsers.Extensions;

public static class AppUsersServiceExtensions
{
    public static IServiceCollection AddAppUsersModule(this IServiceCollection services)
    {
        services.AddScoped<IAppUserService, AppUserService>();

        return services;
    }
}
