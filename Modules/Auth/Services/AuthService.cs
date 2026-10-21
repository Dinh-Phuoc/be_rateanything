using System.Data.Common;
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
        try
        {
            var existingByEmail = await _userManager.FindByEmailAsync(dto.Email);
            if (existingByEmail is not null)
            {
                return ApiResponse.Error<BaseResponse>("Email đã tồn tại");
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
                return ApiResponse.Error<BaseResponse>("Đăng ký tài khoản thất bại, vui lòng kiểm tra lại thông tin");
            }

            _logger.LogInformation("New account registered: {UserName} (Id: {AccountId})", account.UserName, account.Id);
            return ApiResponse.Success("Đăng ký tài khoản thành công");
        }
        catch (DbException ex)
        {
            _logger.LogError("Register failed with database error: {Exception}", ex);
            return ApiResponse.Error<BaseResponse>("Đăng ký tài khoản thất bại, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError("Register failed: {Exception}", ex.Message);
            return ApiResponse.Error<BaseResponse>("Đăng ký tài khoản thất bại, vui lòng thử lại sau");
        }
    }
}