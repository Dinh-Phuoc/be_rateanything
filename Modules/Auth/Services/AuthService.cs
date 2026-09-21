using Microsoft.AspNetCore.Identity;
using Modules.AppUsers.Models;
using Modules.Auth.DTOs;
using Modules.Auth.Interfaces;
using Shared.Responses;

public class AuthService : IAuthService
{
    public readonly UserManager<AppUser> _userManager;
    public readonly ILogger<AuthService> _logger;

    public AuthService(UserManager<AppUser> userManager, ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<BaseResponse> RegisterAsync(RegisterDto dto)
    {
        var existingByUserName = await _userManager.FindByNameAsync(dto.UserName);
        if (existingByUserName is not null)
        {
            return ApiResponse.Error("Tên đăng nhập đã tồn tại");
        }

        var account = new AppUser
        {
            UserName = dto.UserName,
            Email = dto.Email,
        };

        var result = await _userManager.CreateAsync(account, dto.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            _logger.LogWarning("Register failed for {UserName}: {Errors}", dto.UserName, string.Join(", ", errors));
            return ApiResponse.Error("Đăng ký tài khoản thất bại", errors: errors);
        }

        _logger.LogInformation("New account registered: {UserName} (Id: {AccountId})", account.UserName, account.Id);
        return ApiResponse.Success("Đăng ký tài khoản thành công");
    }
}