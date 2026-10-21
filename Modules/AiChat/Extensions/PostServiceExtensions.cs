using Modules.AiChat.Interfaces;
using Modules.AiChat.Services;

namespace Modules.AiChat.Extensions;

public static class AiChatServiceExtensions
{
    public static IServiceCollection AddAiChatModule(this IServiceCollection services)
    {
        services.AddScoped<IAiChatService, AiChatService>();

        return services;
    }
}