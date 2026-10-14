using System.Text.Json;
using Modules.Notifications.Models;

namespace Modules.Notifications.DTOs;

// Re-export for convenience
using NotificationType = Modules.Notifications.Models.NotificationType;

// Base notification metadata interface
public interface IPostNotificationMetadata
{
    Guid GetPrimaryPostId();
}

public class PostNotificationMetadata : IPostNotificationMetadata
{
    public Guid PostId { get; set; }
    public string? AuthorId { get; set; }

    public Guid GetPrimaryPostId() => PostId;
    public string? GetAuthorId() => AuthorId;
}

// Comment notification metadata
public class CommentOnPostMetadata : PostNotificationMetadata
{
    public Guid CommentId { get; set; }

    public Guid GetCommentId() => CommentId;
}

// Reply to comment notification metadata
public class ReplyToCommentMetadata : IPostNotificationMetadata
{
    public Guid PostId { get; set; }
    public Guid ParentCommentId { get; set; }
    public string? ParentCommentAuthorId { get; set; }
    public string? ParentCommentAuthorUserName { get; set; }

    public Guid GetPrimaryPostId() => PostId;
}

// Like notification metadata
public class LikePostMetadata : PostNotificationMetadata
{
}

// Dislike notification metadata
public class DislikePostMetadata : PostNotificationMetadata
{
}

// Metadata serializer helper
public static class NotificationMetadataSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static string Serialize<T>(T metadata) where T : IPostNotificationMetadata
    {
        return JsonSerializer.Serialize(metadata, Options);
    }

    public static T? Deserialize<T>(string? json) where T : class, IPostNotificationMetadata
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options);
        }
        catch
        {
            return null;
        }
    }

    public static IPostNotificationMetadata? Deserialize(string? json, NotificationType type)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return type switch
            {
                NotificationType.CommentOnPost => Deserialize<CommentOnPostMetadata>(json),
                NotificationType.ReplyToComment => Deserialize<ReplyToCommentMetadata>(json),
                NotificationType.LikePost => Deserialize<LikePostMetadata>(json),
                NotificationType.DislikePost => Deserialize<DislikePostMetadata>(json),
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }

    public static Guid? GetPostId(string? json, NotificationType type)
    {
        var metadata = Deserialize(json, type);
        return metadata?.GetPrimaryPostId();
    }
}
