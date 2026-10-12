using Modules.Notifications.Models;

namespace Modules.Notifications.Services;

public static class NotificationGroupingHelper
{
    private static readonly Dictionary<NotificationType, string> ActionVerbsPastTense = new()
    {
        { NotificationType.CommentOnPost, "bình luận" },
        { NotificationType.LikePost, "thích" },
        { NotificationType.DislikePost, "không thích" },
    };

    public static string BuildDisplayText(List<DTOs.NotificationDto> notifications)
    {
        if (notifications.Count == 0) return string.Empty;

        var first = notifications[0];
        var count = notifications.Count;
        var actionVerb = ActionVerbsPastTense.GetValueOrDefault(first.Type, "tương tác");

        if (count == 1)
        {
            return $"{first.ActorUserName} đã {actionVerb} bài viết của bạn";
        }

        if (count == 2)
        {
            return $"{first.ActorUserName} và {notifications[1].ActorUserName} đã {actionVerb} bài viết của bạn";
        }

        return $"{first.ActorUserName} và {count - 1} người khác đã {actionVerb} bài viết của bạn";
    }

    public static DTOs.GroupedNotificationDto CreateGroup(List<DTOs.NotificationDto> notifications)
    {
        if (notifications.Count == 0)
            throw new ArgumentException("Notifications list cannot be empty");

        var first = notifications[0];
        var postId = DTOs.NotificationMetadataSerializer.GetPostId(first.Metadata, first.Type) ?? Guid.Empty;
        Guid? commentId = null;

        if (first.Type == NotificationType.CommentOnPost && !string.IsNullOrEmpty(first.Metadata))
        {
            var metadata = DTOs.NotificationMetadataSerializer.Deserialize<DTOs.CommentOnPostMetadata>(first.Metadata);
            commentId = metadata?.CommentId;
        }

        return new DTOs.GroupedNotificationDto
        {
            Notifications = notifications,
            Type = first.Type,
            Metadata = first.Metadata,
            TotalCount = notifications.Count,
            DisplayText = BuildDisplayText(notifications),
            PrimaryPostId = postId,
            PrimaryCommentId = commentId,
            LatestCreatedAt = notifications.Max(n => n.CreatedAt),
            IsRead = notifications.All(n => n.IsRead),
        };
    }

    public static List<DTOs.GroupedNotificationDto> GroupNotifications(List<DTOs.NotificationDto> notifications)
    {
        var groups = notifications
            .GroupBy(n => new { n.Type, n.Metadata })
            .Select(g => CreateGroup(g.ToList()))
            .OrderByDescending(g => g.LatestCreatedAt)
            .ToList();

        return groups;
    }
}
