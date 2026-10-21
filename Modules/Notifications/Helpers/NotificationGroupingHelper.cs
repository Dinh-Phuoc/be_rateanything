using Modules.Notifications.Models;
using Modules.Notifications.Helpers;
using Modules.Notifications.DTOs;

namespace Modules.Notifications.Services;

public static class NotificationGroupingHelper
{
    private static readonly Dictionary<NotificationType, string> ActionVerbsPastTense = new()
    {
        { NotificationType.CommentOnPost, "bình luận" },
        { NotificationType.ReplyToComment, "trả lời" },
        { NotificationType.LikePost, "thích" },
        { NotificationType.DislikePost, "không thích" },
    };

    public static string BuildDisplayText(List<NotificationForGroupingDto> notifications)
    {
        if (notifications.Count == 0) return string.Empty;

        var first = notifications[0];
        var count = notifications.Count;
        var actionVerb = ActionVerbsPastTense.GetValueOrDefault(first.Type, "tương tác");

        // Special handling for reply notifications - mention the parent comment author
        if (first.Type == NotificationType.ReplyToComment)
        {
            if (count == 1)
            {
                return $"<p class=\"text-sm text-muted-foreground\"><span class=\"text-black\">{first.ActorUserName}</span> đã trả lời bình luận của bạn</p>";
            }
            if (count == 2)
            {
                return $"<p class=\"text-sm text-muted-foreground\"><span class=\"text-black\">{first.ActorUserName}</span> và <span class=\"text-black\">{notifications[1].ActorUserName}</span> đã trả lời bình luận của bạn</p>";
            }
            return $"<p class=\"text-sm text-muted-foreground\"><span class=\"text-black\">{first.ActorUserName}</span> và <span class=\"text-black\">{count - 1} người khác</span> đã trả lời bình luận của bạn</p>";
        }

        if (count == 1)
        {
            return $"<p class=\"text-sm text-muted-foreground\"><span class=\"text-black\">{first.ActorUserName}</span> đã {actionVerb} bài viết của bạn</p>";
        }

        if (count == 2)
        {
            return $"<p class=\"text-sm text-muted-foreground\"><span class=\"text-black\">{first.ActorUserName}</span> và <span class=\"text-black\">{notifications[1].ActorUserName}</span> đã {actionVerb} bài viết của bạn</p>";
        }

        return $"<p class=\"text-sm text-muted-foreground\"><span class=\"text-black\">{first.ActorUserName}</span> và <span class=\"text-black\">{count - 1} người khác</span> đã {actionVerb} bài viết của bạn</p>";
    }

    public static GroupedNotificationDto CreateGroup(List<NotificationForGroupingDto> notifications)
    {
        if (notifications.Count == 0)
            throw new ArgumentException("Notifications list cannot be empty");

        var first = notifications[0];
        var link = first.Metadata != null
            ? NotificationLinkHelper.BuildLink(first.Type, first.Metadata)
            : string.Empty;

        return new GroupedNotificationDto
        {
            FirstNotification = new FirstNotificationDto
            {
                Id = first.Id,
                ActorUserName = first.ActorUserName,
                ActorAvatarUrl = first.ActorAvatarUrl,
            },
            Notifications = notifications.Select(n => new NotificationDto { Id = n.Id, IsRead = n.IsRead }).ToList(),
            Type = first.Type,
            TotalCount = notifications.Count,
            DisplayText = BuildDisplayText(notifications),
            Link = link,
            LatestCreatedAt = notifications.Max(n => n.CreatedAt),
            IsRead = notifications.All(n => n.IsRead),
        };
    }

    public static List<GroupedNotificationDto> GroupNotifications(List<NotificationForGroupingDto> notifications)
    {
        var grouped = notifications
            .GroupBy(notification => new { notification.Type, notification.Metadata })
            .Select(group => CreateGroup([.. group]))
            .OrderByDescending(group => group.LatestCreatedAt)
            .ToList();

        return grouped;
    }
}
