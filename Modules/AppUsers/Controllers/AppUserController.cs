using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.AppUsers.Interfaces;
using Shared.Provider;
using Shared.Responses;

namespace Modules.AppUsers.Controllers;

[ApiController]
[Authorize]
[Route("/users")]
public class AppUserController : ControllerBase
{
    private readonly IAppUserService _appUserService;
    private AuthInfo AuthInfo => HttpContext.Items["AuthInfo"] as AuthInfo ??
                                throw new UnauthorizedAccessException("Không tìm thấy thông tin xác thực");

    public AppUserController(IAppUserService appUserService)
    {
        _appUserService = appUserService;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile([FromQuery] string? userId)
    {
        var response = await _appUserService.GetProfileAsync(AuthInfo, userId);
        return response.ToActionResult();
    }
}