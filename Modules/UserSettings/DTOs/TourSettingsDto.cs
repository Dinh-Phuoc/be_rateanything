namespace Modules.UserSettings.DTOs;

/// <summary>
/// DTO for retrieving tour settings.
/// </summary>
public class TourSettingsResponseDto
{
    public bool HasCompletedCreatePostTour { get; set; }
    public bool HasCompletedAiChatTour { get; set; }
}

/// <summary>
/// DTO for updating tour settings.
/// </summary>
public class UpdateTourSettingsDto
{
    public bool HasCompletedCreatePostTour { get; set; }
    public bool HasCompletedAiChatTour { get; set; }
}
