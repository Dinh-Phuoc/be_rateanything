using Modules.Notifications.Models;

namespace Modules.Notifications.DTOs;

// Minimal DTO for marking read
public class NotificationDto
{
    public Guid Id { get; set; }
    public bool IsRead { get; set; }
}

// First notification info for display
public class FirstNotificationDto
{
    public Guid Id { get; set; }
    public string? ActorUserName { get; set; }
    public string? ActorAvatarUrl { get; set; }
}

// Grouped notification - groups notifications with same type and metadata
public class GroupedNotificationDto
{
    public FirstNotificationDto FirstNotification { get; set; } = new();
    public List<NotificationDto> Notifications { get; set; } = [];
    public NotificationType Type { get; set; }
    public int TotalCount { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
    public DateTime LatestCreatedAt { get; set; }
    public bool IsRead { get; set; }
}

// Full notification data for grouping (internal use only)
public class NotificationForGroupingDto
{
    public Guid Id { get; set; }
    public required string ActorUserId { get; set; }
    public required string ActorUserName { get; set; }
    public string? ActorAvatarUrl { get; set; }
    public NotificationType Type { get; set; }
    public required string Metadata { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
