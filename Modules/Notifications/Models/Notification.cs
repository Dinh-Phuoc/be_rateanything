using Modules.AppUsers.Models;

namespace Modules.Notifications.Models;

public enum NotificationType
{
    CommentOnPost,
    ReplyToComment,
    LikePost,
    DislikePost,
}

public class Notification
{
    public Guid Id { get; set; }
    public required string RecipientUserId { get; set; }
    public required string ActorUserId { get; set; }
    public NotificationType Type { get; set; }

    // JSON metadata for type-specific data
    public required string Metadata { get; set; }

    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AppUser? RecipientUser { get; set; }
    public AppUser? ActorUser { get; set; }
}
