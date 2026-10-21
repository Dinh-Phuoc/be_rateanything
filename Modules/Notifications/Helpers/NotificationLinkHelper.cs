using System.Text.Json;
using Modules.Notifications.DTOs;
using Modules.Notifications.Models;

namespace Modules.Notifications.Helpers;

public static class NotificationLinkHelper
{
    public static string BuildLink(NotificationType type, string? metadata)
    {
        if (string.IsNullOrEmpty(metadata))
            return string.Empty;

        return type switch
        {
            NotificationType.CommentOnPost => BuildPostLink(metadata),
            NotificationType.ReplyToComment => BuildReplyLink(metadata),
            NotificationType.LikePost => BuildPostLink(metadata),
            NotificationType.DislikePost => BuildPostLink(metadata),
            _ => string.Empty,
        };
    }

    private static string BuildPostLink(string metadata)
    {
        var parsed = JsonSerializer.Deserialize<PostNotificationMetadata>(
            metadata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (parsed == null || parsed.PostId == Guid.Empty)
            return string.Empty;

        return $"/connoisseur/{parsed.PostId}";
    }

    private static string BuildReplyLink(string metadata)
    {
        var parsed = JsonSerializer.Deserialize<ReplyToCommentMetadata>(
            metadata, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (parsed == null || parsed.PostId == Guid.Empty)
            return string.Empty;

        return parsed.ParentCommentId != Guid.Empty
            ? $"/connoisseur/{parsed.PostId}?commentId={parsed.ParentCommentId}"
            : $"/connoisseur/{parsed.PostId}";
    }
}
