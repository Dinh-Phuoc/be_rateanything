using DotNetEnv;
using Serilog;
using Shared.Extensions;
using Shared.Logging;
using Modules.Auth.Extensions;
using Modules.AppUsers.Extensions;
using Modules.Posts.Extensions;
using Modules.Uploads.Extensions;

Env.Load();
SerilogConfigurator.Configure();

try
{
    Log.Information("Starting up RateAnything.Api");

    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    builder.Services
        .AddInfrastructure(builder.Configuration)
        .AddAuthModule(builder.Configuration)
        .AddAppUsersModule()
        .AddPostModule()
        .AddUploadsModule(builder.Configuration)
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