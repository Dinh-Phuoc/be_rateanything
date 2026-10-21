using Modules.UserSettings.DTOs;
using Shared.Responses;

namespace Modules.UserSettings.Interfaces;

public interface IUserSettingsService
{
    /// <summary>
    /// Gets or initializes tour settings for the authenticated user.
    /// Creates and persists default settings on first access.
    /// </summary>
    Task<BaseResponse<TourSettingsResponseDto>> GetOrInitializeTourSettingsAsync(string userId);

    /// <summary>
    /// Updates tour settings for the authenticated user.
    /// Initializes with defaults if the record doesn't exist.
    /// </summary>
    Task<BaseResponse<TourSettingsResponseDto>> UpdateTourSettingsAsync(string userId, UpdateTourSettingsDto dto);
}
