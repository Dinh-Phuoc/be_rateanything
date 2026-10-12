namespace Shared.Extensions;

using Modules.Notifications.Hubs;
using Serilog;
using Shared.Middleware;

public static class WebApplicationExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseSerilogRequestLogging();
        app.UseHttpsRedirection();
        app.UseCors("AllowReact");
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapControllers();
        
        // Map SignalR Hubs
        app.MapHub<NotificationHub>("/hubs/notifications");

        return app;
    }
}