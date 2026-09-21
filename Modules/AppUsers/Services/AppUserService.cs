using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Modules.AppUsers.DTOs;
using Modules.AppUsers.Interfaces;
using Modules.AppUsers.Models;
using Shared.Data;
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

    public async Task<BaseResponse> GetProfileAsync(AuthInfo authInfo)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(authInfo.CurrentUser.Id);
            Console.WriteLine(JsonSerializer.Serialize(user));
            if (user == null)
            {
                _logger.LogError("User not found");
                return ApiResponse.NotFound("Không tìm thấy thông tin tài khoản hợp lệ");
            }

            return ApiResponse.Success(new ProfileResponseDto
            {
                Id = user.Id,
                FullName = !string.IsNullOrEmpty(user.FullName) ? user.FullName : user.UserName!,
                CreatedAt = user.CreatedAt,
                AvatarUrl = user.AvatarUrl!,
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile");
            return ApiResponse.Error(ex.Message);
        }
    }
}