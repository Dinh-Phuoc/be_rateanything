using Modules.AppUsers.Models;

namespace Modules.UserSettings.Models;

/// <summary>
/// User settings entity with composite primary key (UserId, Type).
/// Supports multiple settings types through the Type enum.
/// </summary>
public class UserSettings
{
    /// <summary>
    /// User ID matching AppUser primary key type.
    /// </summary>
    public string UserId { get; set; } = null!;

    /// <summary>
    /// Type of settings (e.g., Tour, Appearance, etc.).
    /// </summary>
    public UserSettingsType Type { get; set; }

    /// <summary>
    /// JSON configuration for the settings type.
    /// </summary>
    public string Settings { get; set; } = "{}";

    /// <summary>
    /// Timestamp when the record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Timestamp when the record was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Navigation property to the associated AppUser.
    /// </summary>
    public AppUser User { get; set; } = null!;
}
