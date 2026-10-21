using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Modules.Notifications.DTOs;
using Modules.Notifications.Models;
using Shared.Data;
using Shared.Hub;
using Shared.Provider;

namespace Modules.Notifications.Services;

public interface INotificationCreator
{
    Task CreateCommentNotificationAsync(BaseInfoJobs baseInfoJobs, Guid postId, Guid commentId);
    Task CreateReplyNotificationAsync(BaseInfoJobs baseInfoJobs, Guid postId, Guid parentCommentId, string parentCommentAuthorId, string parentCommentAuthorUserName);
    Task CreateReactionNotificationAsync(BaseInfoJobs baseInfoJobs, Guid postId, NotificationType type);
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

    public async Task CreateCommentNotificationAsync(BaseInfoJobs baseInfoJobs, Guid postId, Guid commentId)
    {
        try
        {
            var post = await _context.Posts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == postId);

            if (post == null) return;
            if (post.AuthorId == baseInfoJobs.UserId) return;

            var metadata = new CommentOnPostMetadata
            {
                PostId = postId,
                AuthorId = post.AuthorId,
                CommentId = commentId
            };

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = post.AuthorId,
                ActorUserId = baseInfoJobs.UserId,
                Type = NotificationType.CommentOnPost,
                Metadata = NotificationMetadataSerializer.Serialize(metadata),
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Comment notification created for post {PostId} by user {ActorId}",
                postId, baseInfoJobs.UserId);

            // Fire-and-forget SignalR
            _ = _hubSender.SendNotificationAsync(post.AuthorId, baseInfoJobs, notification);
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

    public async Task CreateReplyNotificationAsync(
        BaseInfoJobs baseInfoJobs,
        Guid postId,
        Guid parentCommentId,
        string parentCommentAuthorId,
        string parentCommentAuthorUserName)
    {
        try
        {
            // Don't notify yourself
            if (parentCommentAuthorId == baseInfoJobs.UserId) return;

            var metadata = new ReplyToCommentMetadata
            {
                PostId = postId,
                ParentCommentId = parentCommentId,
                ParentCommentAuthorId = parentCommentAuthorId,
                ParentCommentAuthorUserName = parentCommentAuthorUserName
            };

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = parentCommentAuthorId,
                ActorUserId = baseInfoJobs.UserId,
                Type = NotificationType.ReplyToComment,
                Metadata = NotificationMetadataSerializer.Serialize(metadata),
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reply notification created for comment {ParentCommentId} by user {ActorId}",
                parentCommentId, baseInfoJobs.UserId);

            // Fire-and-forget SignalR
            _ = _hubSender.SendNotificationAsync(parentCommentAuthorId, baseInfoJobs, notification);
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while creating reply notification");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error creating reply notification");
        }
    }

    public async Task CreateReactionNotificationAsync(BaseInfoJobs baseInfoJobs, Guid postId, NotificationType type)
    {
        try
        {
            var post = await _context.Posts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == postId);

            if (post == null) return;
            if (post.AuthorId == baseInfoJobs.UserId) return;

            string metadataJson = type switch
            {
                NotificationType.LikePost or
                NotificationType.DislikePost => NotificationMetadataSerializer.Serialize(
                    new DislikePostMetadata
                    {
                        PostId = postId,
                        AuthorId = post.AuthorId
                    }),
                _ => string.Empty,
            };

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = post.AuthorId,
                ActorUserId = baseInfoJobs.UserId,
                Type = type,
                Metadata = metadataJson,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Reaction notification created for post {PostId} by user {ActorId}",
                postId, baseInfoJobs.UserId);

            // Fire-and-forget SignalR
            _ = _hubSender.SendNotificationAsync(post.AuthorId, baseInfoJobs, notification);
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
