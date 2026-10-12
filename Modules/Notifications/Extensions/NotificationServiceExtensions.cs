using Microsoft.AspNetCore.SignalR;
using Modules.Notifications.Hubs;
using Modules.Notifications.Interfaces;
using Modules.Notifications.Services;
using Shared.Hub;

namespace Modules.Notifications.Extensions;

public static class NotificationServiceExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        // Register SignalR Hub
        services.AddSignalR();

        // Register Hub sender
        services.AddSingleton<INotificationHubSender, NotificationHubSender>();

        // Register services
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationCreator, NotificationCreator>();

        return services;
    }
}
