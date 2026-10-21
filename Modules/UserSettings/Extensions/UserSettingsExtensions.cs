namespace Modules.UserSettings.Extensions;

using Modules.UserSettings.Interfaces;
using Modules.UserSettings.Services;

public static class UserSettingsExtensions
{
    public static IServiceCollection AddUserSettingsModule(this IServiceCollection services)
    {
        services.AddScoped<IUserSettingsService, UserSettingsService>();

        return services;
    }
}
