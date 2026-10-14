using System.Threading.Channels;
using Modules.Notifications.Models;
using Modules.Notifications.Services;

namespace Shared.BackgroundJobs;

public record CreateNotificationJob(
    BaseInfoJobs BaseInfoJobs,
    Guid PostId,
    Guid? CommentId,
    NotificationType Type,
    string? ParentCommentAuthorId = null  // For ReplyToComment notifications
);

public interface INotificationQueue
{
    ValueTask EnqueueAsync(CreateNotificationJob job, CancellationToken ct = default);
    IAsyncEnumerable<CreateNotificationJob> DequeueAllAsync(CancellationToken ct = default);
}

public class NotificationQueue : INotificationQueue
{
    private readonly Channel<CreateNotificationJob> _channel = Channel.CreateBounded<CreateNotificationJob>(
        new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(CreateNotificationJob job, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(job, ct);

    public IAsyncEnumerable<CreateNotificationJob> DequeueAllAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAllAsync(ct);
}

public class NotificationWorker : BackgroundService
{
    private readonly INotificationQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationWorker> _logger;

    public NotificationWorker(
        INotificationQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var notificationCreator = scope.ServiceProvider.GetRequiredService<INotificationCreator>();

                if (job.Type == NotificationType.ReplyToComment && job.CommentId.HasValue && !string.IsNullOrEmpty(job.ParentCommentAuthorId))
                {
                    // Handle reply to comment notification
                    await notificationCreator.CreateReplyNotificationAsync(
                        job.BaseInfoJobs,
                        job.PostId,
                        job.CommentId.Value,
                        job.ParentCommentAuthorId,
                        string.Empty  // UserName will be fetched if needed
                    );
                }
                else if (job.CommentId.HasValue)
                {
                    await notificationCreator.CreateCommentNotificationAsync(
                        job.BaseInfoJobs, job.PostId, job.CommentId.Value);
                }
                else
                {
                    await notificationCreator.CreateReactionNotificationAsync(
                        job.BaseInfoJobs, job.PostId, job.Type);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create notification for post {PostId}", job.PostId);
            }
        }
    }
}
