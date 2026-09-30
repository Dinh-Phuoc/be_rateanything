using Modules.Posts.Interfaces;
using Modules.Posts.Services;

namespace Modules.Posts.Extensions;

public static class PostServiceExtensions
{
    public static IServiceCollection AddPostModule(this IServiceCollection services)
    {
        services.AddScoped<IPostService, PostService>();

        return services;
    }
}