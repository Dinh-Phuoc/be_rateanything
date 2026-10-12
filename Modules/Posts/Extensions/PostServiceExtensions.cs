using System.Security.Claims;
using System.Threading.RateLimiting;
using Modules.Posts.Interfaces;
using Modules.Posts.Services;
using Shared.BackgroundJobs;
using Shared.Responses;

namespace Modules.Posts.Extensions;

public static class PostServiceExtensions
{
    public static IServiceCollection AddPostModule(this IServiceCollection services)
    {
        services.AddScoped<IPostService>(sp =>
        {
            var context = sp.GetRequiredService<Shared.Data.AppDbContext>();
            var logger = sp.GetRequiredService<ILogger<PostService>>();
            var notificationQueue = sp.GetService<INotificationQueue>();
            return new PostService(context, logger, notificationQueue);
        });
        
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/json";

                await context.HttpContext.Response.WriteAsJsonAsync(
                    ApiResponse.TooManyRequests<BaseResponse>(),
                    cancellationToken
                );
            };

            options.AddPolicy("TogglePolicy", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,          // tối đa 10 request
                    Window = TimeSpan.FromSeconds(10), // trong 10 giây
                }));
        });

        return services;
    }
}