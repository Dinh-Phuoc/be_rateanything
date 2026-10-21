namespace Modules.UserSettings.Models;

/// <summary>
/// Tour-specific settings model.
/// Centralizes default values for tour completion states.
/// </summary>
public class TourSettings
{
    public bool HasCompletedCreatePostTour { get; set; } = false;
    public bool HasCompletedAiChatTour { get; set; } = false;

    /// <summary>
    /// Returns the default TourSettings with all values set to defaults.
    /// </summary>
    public static TourSettings CreateDefault() => new();
}
