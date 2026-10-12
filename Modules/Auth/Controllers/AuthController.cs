namespace Modules.Auth.Controllers;

using System.Data.Common;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Modules.AppUsers.Models;
using Modules.Auth.DTOs;
using Modules.Auth.Interfaces;
using Modules.Auth.Services;
using Shared.Responses;

[ApiController]
[Route("/auth")]
public class AuthController : ControllerBase
{
    private const string AccessTokenCookieName = "accessToken";
    private const string RefreshTokenCookieName = "refreshToken";

    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IAuthService _authService;
    private readonly IAccessTokenService _accessTokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IGoogleAuthService _googleAuthService;
    private const string GoogleLoginProvider = "Google";
    private readonly IAntiforgery _antiforgery;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IAuthService authService,
        IAccessTokenService accessTokenService,
        IRefreshTokenService refreshTokenService,
        IGoogleAuthService googleAuthService,
        IAntiforgery antiforgery,
        IConfiguration config,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _accessTokenService = accessTokenService;
        _refreshTokenService = refreshTokenService;
        _authService = authService;
        _googleAuthService = googleAuthService;
        _antiforgery = antiforgery;
        _config = config;
        _logger = logger;
    }

    [HttpGet("csrf-token")]
    public IActionResult GetCsrfToken()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-REQUEST-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
        });

        return ApiResponse.Success("CSRF token generated successfully").ToActionResult();
    }

    [HttpPost("register")]
    public async Task<ActionResult<BaseResponse>> Register(RegisterDto dto)
    {
        var result = await _authService.RegisterAsync(dto);
        return result.ToActionResult();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        try
        {
            var account = await _userManager.FindByEmailAsync(dto.Email);

            if (account is null)
            {
                _logger.LogWarning("Failed login attempt for unknown identifier {Email}", dto.Email);
                return ApiResponse.Error<BaseResponse>("Email hoặc mật khẩu không chính xác, vui lòng kiểm tra lại").ToActionResult();
            }

            var result = await _signInManager.CheckPasswordSignInAsync(account, dto.Password, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                _logger.LogWarning("AppUser locked out: {UserName} (Id: {AccountId})", account.UserName, account.Id);
                return ApiResponse.Error<BaseResponse>("Tài khoản tạm khóa do đăng nhập sai quá nhiều lần, vui lòng thử lại sau", 423).ToActionResult();
            }

            if (!result.Succeeded)
            {
                _logger.LogWarning("Failed login attempt for {Email}", dto.Email);
                return ApiResponse.Error<BaseResponse>("Email hoặc mật khẩu không chính xác, vui lòng kiểm tra lại").ToActionResult();
            }

            _logger.LogInformation("AppUser logged in: {UserName} (Id: {AccountId})", account.UserName, account.Id);

            await BuildAuthResponseAsync(account);
            return ApiResponse.Success("Đăng nhập thành công").ToActionResult();
        }
        catch (DbException ex)
        {
            _logger.LogWarning("Failed login attempt with database error: {Exception}", ex);
            return ApiResponse.Error<BaseResponse>("Đăng nhập thất bại, vui lòng thử lại sau").ToActionResult();
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed login attempt: {Exception}", ex.Message);
            return ApiResponse.Error<BaseResponse>("Đăng nhập thất bại, vui lòng thử lại sau").ToActionResult();
            throw;
        }
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin(GoogleLoginDto dto)
    {
        try
        {
            var payload = await _googleAuthService.VerifyIdTokenAsync(dto.IdToken);

            if (payload is null)
            {
                return ApiResponse.Unauthorized<BaseResponse>("Google ID token không hợp lệ").ToActionResult();
            }

            if (!payload.EmailVerified)
            {
                _logger.LogWarning("Google login rejected: email not verified for {Email}", payload.Email);
                return ApiResponse.Unauthorized<BaseResponse>("Email Google chưa được xác thực").ToActionResult();
            }

            // Kiểm tra đã từng đăng nhập Google trước đó chưa
            var account = await _userManager.FindByLoginAsync(GoogleLoginProvider, payload.Subject);

            if (account is null)
            {
                // Chưa từng dùng Google — kiểm tra email đã tồn tại chưa
                account = await _userManager.FindByEmailAsync(payload.Email);

                if (account is null)
                {
                    // Hoàn toàn user mới — tạo account, dùng Email làm UserName
                    account = new AppUser
                    {
                        UserName = payload.Name,
                        Email = payload.Email,
                        AvatarUrl = payload.Picture,
                        EmailConfirmed = true,
                    };

                    var createResult = await _userManager.CreateAsync(account);
                    if (!createResult.Succeeded)
                    {
                        var errors = createResult.Errors.Select(e => e.Description).ToList();
                        _logger.LogWarning("Google account creation failed for {Email}: {Errors}",
                            payload.Email, string.Join(", ", errors));

                        return ApiResponse.Error<BaseResponse>("Không thể tạo tài khoản, vui lòng thử lại sau").ToActionResult();
                    }

                    _logger.LogInformation("New account created via Google: {Email} (Id: {AccountId})", account.Email, account.Id);
                }
                else
                {
                    _logger.LogInformation("Linking Google login to existing account: {Email} (Id: {AccountId})", account.Email, account.Id);
                }

                // Liên kết Google vào account
                var loginInfo = new UserLoginInfo(GoogleLoginProvider, payload.Subject, GoogleLoginProvider);
                var linkResult = await _userManager.AddLoginAsync(account, loginInfo);

                if (!linkResult.Succeeded)
                {
                    var errors = linkResult.Errors.Select(e => e.Description).ToList();
                    _logger.LogWarning("Failed to link Google login for {Email}: {Errors}",
                        payload.Email, string.Join(", ", errors));
                    return ApiResponse.Error<BaseResponse>("Không thể liên kết tài khoản Google, vui lòng thử lại sau").ToActionResult();
                }
            }

            _logger.LogInformation("Account logged in via Google: {Email} (Id: {AccountId})", account.Email, account.Id);

            await BuildAuthResponseAsync(account);
            return ApiResponse.Success("Đăng nhập Google thành công").ToActionResult();
        }
        catch (DbException ex)
        {
            _logger.LogWarning("Google login failed with database error: {Exception}", ex);
            return ApiResponse.Error<BaseResponse>("Đăng nhập Google thất bại, vui lòng thử lại sau").ToActionResult();
        }
        catch (Exception ex)
        {
            _logger.LogError("Google login failed: {Exception}", ex.Message);
            return ApiResponse.Error<BaseResponse>("Đăng nhập Google thất bại, vui lòng thử lại sau").ToActionResult();
        }
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> Refresh()
    {
        var token = Request.Cookies[RefreshTokenCookieName];
        if (string.IsNullOrEmpty(token))
        {
            return ApiResponse.Unauthorized<BaseResponse>("Không tìm thấy refresh token").ToActionResult();
        }

        var existingToken = await _refreshTokenService.GetActiveTokenAsync(token);
        if (existingToken is null)
        {
            _logger.LogWarning("Invalid refresh token: {Token}", token);
            return ApiResponse.Unauthorized<BaseResponse>("Refresh token không hợp lệ hoặc đã hết hạn").ToActionResult();
        }

        await _refreshTokenService.RevokeAsync(token);
        _logger.LogInformation("Token refreshed for account {UserId}", existingToken.UserId);

        await BuildAuthResponseAsync(existingToken.AppUser);
        return ApiResponse.Success("Làm mới token thành công").ToActionResult();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var token = Request.Cookies[RefreshTokenCookieName];
        if (!string.IsNullOrEmpty(token))
        {
            await _refreshTokenService.RevokeAsync(token);
        }

        Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions { Path = "/api/auth" });
        Response.Cookies.Delete(AccessTokenCookieName, new CookieOptions { Path = "/" });

        return ApiResponse.Success("Đăng xuất thành công").ToActionResult();
    }

    private async Task BuildAuthResponseAsync(AppUser account)
    {
        var accessToken = _accessTokenService.GenerateToken(account);
        var refreshToken = await _refreshTokenService.GenerateAsync(account);

        // var accessTokenExpiryMinutes = double.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");
        var accessTokenExpiryMinutes = 15;

        Response.Cookies.Append(AccessTokenCookieName, accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddSeconds(accessTokenExpiryMinutes),
        });

        Response.Cookies.Append(RefreshTokenCookieName, refreshToken.Token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/auth",
            Expires = DateTimeOffset.UtcNow.AddDays(7),
        });
    }
}