using DotNetEnv;
using Serilog;
using Shared.Extensions;
using Shared.Logging;
using Modules.Auth.Extensions;
using Modules.AppUsers.Extensions;
using Modules.Posts.Extensions;
using Modules.Uploads.Extensions;
using Modules.Llm.Extensions;
using Modules.AiChat.Extensions;
using Modules.Notifications.Extensions;
using Modules.UserSettings.Extensions;

Env.Load();
SerilogConfigurator.Configure();

try
{
    Log.Information("Starting up RateAnything.Api");

    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Services
        .AddBackgroundJobs()
        .AddInfrastructure(builder.Configuration)
        .AddAuthModule(builder.Configuration)
        .AddAppUsersModule()
        .AddLlmService()
        .AddPostModule()
        .AddAiChatModule()
        .AddUploadsModule(builder.Configuration)
        .AddNotificationsModule()
        .AddUserSettingsModule()
        .AddApiServices();

    var app = builder.Build();

    app.UseApiPipeline();
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}