using System.Data.Common;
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
                            UserName = u.UserName!,
                            Email = u.Email!,
                            CreatedAt = u.CreatedAt,
                            AvatarUrl = u.AvatarUrl!,
                        };

            var profile = await query.SingleOrDefaultAsync();

            if (profile is null)
            {
                _logger.LogError("User not found");
                return ApiResponse.NotFound<BaseResponse>("Không tìm thấy thông tin tài khoản hợp lệ");
            }

            return ApiResponse.Success(new ProfileResponseDto
            {
                Id = profile.Id,
                UserName = !string.IsNullOrEmpty(profile.UserName) ? profile.UserName : "Test User",
                Email = profile.Email,
                CreatedAt = profile.CreatedAt,
                AvatarUrl = profile.AvatarUrl,
            });
        }
        catch (DbException ex)
        {
            _logger.LogError("Failed to get profile with database error: {Exception}", ex);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi khi lấy thông tin tài khoản, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile");
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi khi lấy thông tin tài khoản, vui lòng thử lại sau");
        }
    }
}