namespace Modules.Auth.Extensions;

using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Modules.AppUsers.Models;
using Modules.Auth.Interfaces;
using Modules.Auth.Services;
using Shared.Data;
using Shared.Provider;
using Shared.Responses;

public static class AuthServiceExtensions
{
    public static IServiceCollection AddAuthModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireDigit = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.AddSingleton<IAccessTokenService, AccessTokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IGoogleAuthService, GoogleAuthService>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidAudience = configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!)),
            };

            options.Events = new JwtBearerEvents
            {
                // Lấy token từ cookie
                OnMessageReceived = context =>
                {
                    if (context.Request.Cookies.TryGetValue("accessToken", out var token))
                    {
                        context.Token = token;
                    }
                    return Task.CompletedTask;
                },

                OnTokenValidated = async context =>
                {
                    var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                    var accountId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                    if (string.IsNullOrEmpty(accountId))
                    {
                        context.HttpContext.Items["AuthInfo"] = null;
                        return;
                    }

                    var currentUser = await userManager.FindByIdAsync(accountId);

                    if (currentUser is null || currentUser.IsLockedOut || currentUser.DeletedAt is not null)
                    {
                        context.Fail("Tài khoản không hợp lệ hoặc đã bị khoá");
                        return;
                    }

                    var authInfo = new AuthInfo { CurrentUser = currentUser };
                    context.HttpContext.Items["AuthInfo"] = authInfo;
                },

                OnChallenge = async context =>
                {
                    context.HandleResponse();

                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";

                    var response = ApiResponse.Unauthorized<BaseResponse>("Vui lòng đăng nhập để tiếp tục");

                    await context.Response.WriteAsJsonAsync(response);
                }
            };
        });

        return services;
    }
}