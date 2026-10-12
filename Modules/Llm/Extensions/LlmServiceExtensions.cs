using Modules.Llm.Services;
using Modules.Llm.Interfaces;
using Modules.Llm.Tools;

namespace Modules.Llm.Extensions;

public static class LlmServiceExtensions
{
    public static IServiceCollection AddLlmService(this IServiceCollection services)
    {
        services.AddScoped<ILlmService, LlmService>();
        services.AddScoped<IAiTool, CreatePostTool>();
        services.AddMemoryCache();
        return services;
    }
}