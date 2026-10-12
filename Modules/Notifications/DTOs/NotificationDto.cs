using Modules.Notifications.Models;

namespace Modules.Notifications.DTOs;

// DTO for individual notification
public class NotificationDto
{
    public Guid Id { get; set; }
    public required string ActorUserId { get; set; }
    public required string ActorUserName { get; set; }
    public string? ActorAvatarUrl { get; set; }
    public NotificationType Type { get; set; }
    public string? Metadata { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Grouped notification - groups notifications with same type and metadata
public class GroupedNotificationDto
{
    public List<NotificationDto> Notifications { get; set; } = [];
    public NotificationType Type { get; set; }
    public string? Metadata { get; set; }
    public int TotalCount { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public Guid PrimaryPostId { get; set; }
    public Guid? PrimaryCommentId { get; set; }
    public DateTime LatestCreatedAt { get; set; }
    public bool IsRead { get; set; }
}

// Cursor paginated response
public class CursorPaginatedNotificationsResponse
{
    public List<GroupedNotificationDto> Items { get; set; } = [];
    public string? NextCursor { get; set; }
    public bool HasNext { get; set; }
}
