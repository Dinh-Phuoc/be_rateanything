using System.Text.Json;
using Modules.Notifications.Models;

namespace Modules.Notifications.DTOs;

// Re-export for convenience
using NotificationType = Modules.Notifications.Models.NotificationType;

// Base notification metadata interface
public interface INotificationMetadata
{
    Guid GetPrimaryPostId();
}

// Comment notification metadata
public sealed record CommentOnPostMetadata(
    Guid PostId,
    Guid CommentId
) : INotificationMetadata
{
    public Guid GetPrimaryPostId() => PostId;
}

// Like notification metadata
public sealed record LikePostMetadata(
    Guid PostId
) : INotificationMetadata
{
    public Guid GetPrimaryPostId() => PostId;
}

// Dislike notification metadata
public sealed record DislikePostMetadata(
    Guid PostId
) : INotificationMetadata
{
    public Guid GetPrimaryPostId() => PostId;
}

// Metadata serializer helper
public static class NotificationMetadataSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static string Serialize<T>(T metadata) where T : INotificationMetadata
    {
        return JsonSerializer.Serialize(metadata, Options);
    }

    public static T? Deserialize<T>(string? json) where T : class, INotificationMetadata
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

    public static INotificationMetadata? Deserialize(string? json, NotificationType type)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            return type switch
            {
                NotificationType.CommentOnPost => Deserialize<CommentOnPostMetadata>(json),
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
