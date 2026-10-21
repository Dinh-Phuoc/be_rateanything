using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.AppUsers.Interfaces;
using Shared.Common;
using Shared.Provider;

namespace Modules.AppUsers.Controllers;

[ApiController]
[Authorize]
[Route("/users")]
public class AppUserController : ControllerBase
{
    private readonly IAppUserService _appUserService;
    private readonly ICurrentUserProvider _currentUserProvider;
    public AppUserController(IAppUserService appUserService, ICurrentUserProvider currentUserProvider)
    {
        _appUserService = appUserService;
        _currentUserProvider = currentUserProvider;
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile([FromQuery] string? userId)
    {
        var response = await _appUserService.GetProfileAsync(_currentUserProvider.AuthInfo, userId);
        return response.ToActionResult();
    }

    [HttpPost("{userId}/follow")]
    public async Task<IActionResult> FollowUser(string userId)
    {
        var response = await _appUserService.FollowUserAsync(_currentUserProvider.AuthInfo, userId);
        return response.ToActionResult();
    }

    [HttpDelete("{userId}/follow")]
    public async Task<IActionResult> UnfollowUser(string userId)
    {
        var response = await _appUserService.UnfollowUserAsync(_currentUserProvider.AuthInfo, userId);
        return response.ToActionResult();
    }

    [HttpGet("{userId}/followers")]
    public async Task<IActionResult> GetFollowers(
        string userId,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? cursor = null)
    {
        var clientQuery = new ClientQuery { PageSize = pageSize, Cursor = cursor };
        var response = await _appUserService.GetFollowersAsync(_currentUserProvider.AuthInfo, userId, clientQuery);
        return response.ToActionResult();
    }

    [HttpGet("{userId}/following")]
    public async Task<IActionResult> GetFollowing(
        string userId,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? cursor = null)
    {
        var clientQuery = new ClientQuery { PageSize = pageSize, Cursor = cursor };
        var response = await _appUserService.GetFollowingAsync(_currentUserProvider.AuthInfo, userId, clientQuery);
        return response.ToActionResult();
    }

    [HttpGet("{userId}")]
    public async Task<IActionResult> GetUserProfile(string userId)
    {
        var response = await _appUserService.GetUserProfileAsync(_currentUserProvider.AuthInfo, userId);
        return response.ToActionResult();
    }
}