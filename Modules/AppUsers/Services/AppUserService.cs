using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Modules.AppUsers.DTOs;
using Modules.AppUsers.Interfaces;
using Modules.AppUsers.Models;
using Shared.Provider;
using Shared.Responses;

public class AppUserService : IAppUserService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<AppUserService> _logger;
    public AppUserService(UserManager<AppUser> userManager, ILogger<AppUserService> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<BaseResponse> GetProfileAsync(AuthInfo authInfo, string? userId)
    {
        try
        {
            var query = from u in _userManager.Users
                        where u.Id == (userId ?? authInfo.CurrentUser.Id)
                        select new ProfileResponseDto
                        {
                            Id = u.Id,
                            FullName = u.FullName,
                            Email = u.Email!,
                            CreatedAt = u.CreatedAt,
                            AvatarUrl = u.AvatarUrl!,
                        };

            var profile = await query.SingleOrDefaultAsync();

            if (profile is null)
            {
                _logger.LogError("User not found");
                return ApiResponse.NotFound("Không tìm thấy thông tin tài khoản hợp lệ");
            }

            return ApiResponse.Success(new ProfileResponseDto
            {
                Id = profile.Id,
                FullName = !string.IsNullOrEmpty(profile.FullName) ? profile.FullName : "Test User",
                Email = profile.Email,
                CreatedAt = profile.CreatedAt,
                AvatarUrl = profile.AvatarUrl,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile");
            return ApiResponse.Error(ex.Message);
        }
    }
}