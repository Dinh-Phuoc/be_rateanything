namespace Modules.Auth.Controllers;

using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Models;
using Modules.AppUsers.Models;
using Modules.Auth.DTOs;
using Modules.Auth.Interfaces;
using Modules.Auth.Services;
using Shared.Responses;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private const string AccessTokenCookieName = "accessToken";
    private const string RefreshTokenCookieName = "refreshToken";

    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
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
        _googleAuthService = googleAuthService;
        _antiforgery = antiforgery;
        _config = config;
        _logger = logger;
    }

    [HttpGet("csrf-token")]
    public IActionResult GetCsrfToken()
    {
        _logger.LogError(ApiResponse.Error("test", 400, traceId: HttpContext.TraceIdentifier).ToString());
        
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);

        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
        });

        return NoContent();
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var existingByUserName = await _userManager.FindByNameAsync(dto.UserName);
        if (existingByUserName is not null)
        {
            return BadRequest(ApiResponse.Error("Username đã tồn tại", 400, traceId: HttpContext.TraceIdentifier));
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
            return BadRequest(ApiResponse.Error("Đăng ký thất bại", 400, errors: errors, traceId: HttpContext.TraceIdentifier));
        }

        _logger.LogInformation("New account registered: {UserName} (Id: {AccountId})", account.UserName, account.Id);

        await BuildAuthResponseAsync(account);
        return Ok(ApiResponse.Success("Đăng ký thành công", traceId: HttpContext.TraceIdentifier));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        // Cho phép nhập UserName HOẶC Email vào cùng 1 field
        var account = await _userManager.FindByNameAsync(dto.UserName)
            ?? await _userManager.FindByEmailAsync(dto.UserName);

        if (account is null)
        {
            _logger.LogWarning("Failed login attempt for unknown identifier {UserName}", dto.UserName);
            return Unauthorized(ApiResponse.Error("Tài khoản hoặc mật khẩu không đúng", 401, traceId: HttpContext.TraceIdentifier));
        }

        var result = await _signInManager.CheckPasswordSignInAsync(account, dto.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            _logger.LogWarning("AppUser locked out: {UserName} (Id: {AccountId})", account.UserName, account.Id);
            return StatusCode(423, ApiResponse.Error(
                "Tài khoản tạm khóa do đăng nhập sai quá nhiều lần, vui lòng thử lại sau",
                423, traceId: HttpContext.TraceIdentifier));
        }

        if (!result.Succeeded)
        {
            _logger.LogWarning("Failed login attempt for {UserName}", dto.UserName);
            return Unauthorized(ApiResponse.Error("Tài khoản hoặc mật khẩu không đúng", 401, traceId: HttpContext.TraceIdentifier));
        }

        _logger.LogInformation("AppUser logged in: {UserName} (Id: {AccountId})", account.UserName, account.Id);

        await BuildAuthResponseAsync(account);
        return Ok(ApiResponse.Success("Đăng nhập thành công", traceId: HttpContext.TraceIdentifier));
    }

    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin(GoogleLoginDto dto)
    {
        var payload = await _googleAuthService.VerifyIdTokenAsync(dto.IdToken);

        if (payload is null)
        {
            return Unauthorized(ApiResponse.Error("Google ID token không hợp lệ", 401, traceId: HttpContext.TraceIdentifier));
        }

        if (!payload.EmailVerified)
        {
            _logger.LogWarning("Google login rejected: email not verified for {Email}", payload.Email);
            return Unauthorized(ApiResponse.Error("Email Google chưa được xác thực", 401, traceId: HttpContext.TraceIdentifier));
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
                    UserName = payload.Email,
                    Email = payload.Email,
                    FullName = payload.Name ?? payload.Email,
                    AvatarUrl = payload.Picture,
                    EmailConfirmed = true,
                };

                var createResult = await _userManager.CreateAsync(account);
                if (!createResult.Succeeded)
                {
                    var errors = createResult.Errors.Select(e => e.Description).ToList();
                    _logger.LogWarning("Google account creation failed for {Email}: {Errors}",
                        payload.Email, string.Join(", ", errors));
                    return BadRequest(ApiResponse.Error("Không thể tạo tài khoản, vui lòng thử lại sau", 400, errors: errors, traceId: HttpContext.TraceIdentifier));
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
                return BadRequest(ApiResponse.Error("Không thể liên kết tài khoản Google, vui lòng thử lại sau", 400, errors: errors, traceId: HttpContext.TraceIdentifier));
            }
        }

        _logger.LogInformation("Account logged in via Google: {Email} (Id: {AccountId})", account.Email, account.Id);

        await BuildAuthResponseAsync(account);
        return Ok(ApiResponse.Success("Đăng nhập Google thành công", traceId: HttpContext.TraceIdentifier));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var token = Request.Cookies[RefreshTokenCookieName];
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized(ApiResponse.Error("Không tìm thấy refresh token", 401, traceId: HttpContext.TraceIdentifier));
        }

        var existingToken = await _refreshTokenService.GetActiveTokenAsync(token);
        if (existingToken is null)
        {
            return Unauthorized(ApiResponse.Error("Refresh token không hợp lệ hoặc đã hết hạn", 401, traceId: HttpContext.TraceIdentifier));
        }

        await _refreshTokenService.RevokeAsync(token);
        _logger.LogInformation("Token refreshed for account {UserId}", existingToken.UserId);

        await BuildAuthResponseAsync(existingToken.AppUser);
        return Ok(ApiResponse.Success("Làm mới token thành công", traceId: HttpContext.TraceIdentifier));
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

        return NoContent();
    }

    private async Task BuildAuthResponseAsync(AppUser account)
    {
        var accessToken = _accessTokenService.GenerateToken(account);
        var refreshToken = await _refreshTokenService.GenerateAsync(account);

        var accessTokenExpiryMinutes = double.Parse(_config["Jwt:ExpiryMinutes"] ?? "60");

        Response.Cookies.Append(AccessTokenCookieName, accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddMinutes(accessTokenExpiryMinutes),
        });

        Response.Cookies.Append(RefreshTokenCookieName, refreshToken.Token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth",
            Expires = DateTimeOffset.UtcNow.AddDays(7),
        });
    }
}