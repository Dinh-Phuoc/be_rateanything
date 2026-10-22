namespace Shared.Extensions;

using Microsoft.EntityFrameworkCore;
using Shared.Audit;
using Shared.Data;
using Shared.Constants;
using Shared.Provider;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:3000"];

        services.AddCors(options =>
        {
            options.AddPolicy("AllowReact", policy =>
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
        });

        services.AddHttpContextAccessor();
        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options.UseMySql(connectionString, ServerVersionProvider.Resolve());
            // options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
        });

        // Register CurrentUserProvider for authenticated user access
        services.AddScoped<ICurrentUserProvider, CurrentUserProvider>();

        services.AddAntiforgery(options =>
        {
            options.HeaderName = Constants.CSRF_HEADER_NAME;
            options.Cookie.Name = Constants.CSRF_COOKIE_NAME;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.SuppressXFrameOptionsHeader = false;
        });

        return services;
    }
}