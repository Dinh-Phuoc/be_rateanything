using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Modules.Notifications.Data;
using Modules.Notifications.DTOs;
using Modules.Notifications.Models;
using Shared.Data;
using Shared.Hub;

namespace Modules.Notifications.Services;

public interface INotificationCreator
{
    Task CreateCommentNotificationAsync(string actorId, Guid postId, Guid commentId);
    Task CreateReactionNotificationAsync(string actorId, Guid postId, NotificationType type);
}

public class NotificationCreator : INotificationCreator
{
    private readonly AppDbContext _context;
    private readonly INotificationHubSender _hubSender;
    private readonly ILogger<NotificationCreator> _logger;

    public NotificationCreator(
        AppDbContext context,
        ILogger<NotificationCreator> logger,
        INotificationHubSender hubSender)
    {
        _context = context;
        _logger = logger;
        _hubSender = hubSender;
    }

    public async Task CreateCommentNotificationAsync(string actorId, Guid postId, Guid commentId)
    {
        try
        {
            var post = await _context.Posts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == postId);

            if (post == null) return;
            if (post.AuthorId == actorId) return;

            var metadata = new CommentOnPostMetadata(postId, commentId);

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = post.AuthorId,
                ActorUserId = actorId,
                Type = NotificationType.CommentOnPost,
                Metadata = NotificationMetadataSerializer.Serialize(metadata),
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Comment notification created for post {PostId} by user {ActorId}",
                postId, actorId);

            // Fire-and-forget SignalR
            _ = _hubSender.SendNotificationAsync(post.AuthorId, notification);
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while creating comment notification");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error creating comment notification");
        }
    }

    public async Task CreateReactionNotificationAsync(string actorId, Guid postId, NotificationType type)
    {
        try
        {
            var post = await _context.Posts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == postId);

            if (post == null) return;
            if (post.AuthorId == actorId) return;

            string metadataJson = type switch
            {
                NotificationType.LikePost => NotificationMetadataSerializer.Serialize(new LikePostMetadata(postId)),
                NotificationType.DislikePost => NotificationMetadataSerializer.Serialize(new DislikePostMetadata(postId)),
                _ => string.Empty,
            };

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = post.AuthorId,
                ActorUserId = actorId,
                Type = type,
                Metadata = metadataJson,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reaction notification created for post {PostId} by user {ActorId}",
                postId, actorId);

            // Fire-and-forget SignalR
            _ = _hubSender.SendNotificationAsync(post.AuthorId, notification);
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while creating reaction notification");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error creating reaction notification");
        }
    }
}
