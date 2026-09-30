using CloudinaryDotNet;
using Modules.Uploads.Interfaces;
using Modules.Uploads.Services;

namespace Modules.Uploads.Extensions;

public static class UploadsModuleExtensions
{
    public static IServiceCollection AddUploadsModule(this IServiceCollection services, IConfiguration configuration)
    {
        var cloudName = configuration["Cloudinary:CloudName"]!;
        var apiKey = configuration["Cloudinary:ApiKey"]!;
        var apiSecret = configuration["Cloudinary:ApiSecret"]!;

        var account = new Account(cloudName, apiKey, apiSecret);

        services.AddSingleton(new Cloudinary(account));
        services.AddScoped<IUploadService, UploadService>();

        return services;
    }
}