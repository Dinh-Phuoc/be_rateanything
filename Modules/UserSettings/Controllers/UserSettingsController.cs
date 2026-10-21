using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.UserSettings.DTOs;
using Modules.UserSettings.Interfaces;
using Shared.Provider;

namespace Modules.UserSettings.Controllers;

[ApiController]
[Route("users/settings")]
[Authorize]
public class UserSettingsController : ControllerBase
{
    private readonly IUserSettingsService _userSettingsService;
    private readonly ICurrentUserProvider _currentUserProvider;

    public UserSettingsController(
        IUserSettingsService userSettingsService,
        ICurrentUserProvider currentUserProvider)
    {
        _userSettingsService = userSettingsService;
        _currentUserProvider = currentUserProvider;
    }

    /// <summary>
    /// Gets or initializes tour settings for the authenticated user.
    /// Creates and persists default settings on first access.
    /// </summary>
    [HttpGet("tour")]
    public async Task<IActionResult> GetTourSettings()
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _userSettingsService.GetOrInitializeTourSettingsAsync(userId);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Updates tour settings for the authenticated user.
    /// Replaces the complete tour settings object.
    /// </summary>
    [HttpPut("tour")]
    public async Task<IActionResult> UpdateTourSettings([FromBody] UpdateTourSettingsDto dto)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _userSettingsService.UpdateTourSettingsAsync(userId, dto);
        return StatusCode(result.StatusCode, result);
    }
}
