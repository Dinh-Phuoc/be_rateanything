using Modules.Llm.BackgroundJobs;
using Shared.BackgroundJobs;

public static class BackgroundJobExtensions
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services)
    {
        // AI Chat background jobs
        services.AddSingleton<IAssistantTurnQueue, AssistantTurnQueue>();
        services.AddHostedService<AssistantTurnWorker>();

        // Notification background jobs
        services.AddSingleton<INotificationQueue, NotificationQueue>();
        services.AddHostedService<NotificationWorker>();

        return services;
    }
}
