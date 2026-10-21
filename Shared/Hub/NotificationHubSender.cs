using Microsoft.AspNetCore.SignalR;
using Modules.Notifications.DTOs;
using Modules.Notifications.Helpers;
using Modules.Notifications.Hubs;
using Modules.Notifications.Models;

namespace Shared.Hub;

// DTO for SignalR real-time notifications (includes all display info)
public class NotificationSignalDto
{
    public Guid Id { get; set; }
    public required string ActorUserId { get; set; }
    public required string ActorUserName { get; set; }
    public string? ActorAvatarUrl { get; set; }
    public NotificationType Type { get; set; }
    public string? Metadata { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public string Link { get; set; } = string.Empty;
}

public class NotificationHubSender : INotificationHubSender
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationHubSender> _logger;

    public NotificationHubSender(IHubContext<NotificationHub> hubContext, ILogger<NotificationHubSender> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SendNotificationAsync(string recipientUserId, BaseInfoJobs baseInfoJobs, Notification notification)
    {
        try
        {
            var link = NotificationLinkHelper.BuildLink(
                notification.Type, notification.Metadata);

            var dto = new NotificationSignalDto
            {
                Id = notification.Id,
                ActorUserId = baseInfoJobs.UserId,
                ActorUserName = baseInfoJobs.UserName,
                ActorAvatarUrl = baseInfoJobs.UserAvatarUrl,
                Type = notification.Type,
                Metadata = notification.Metadata,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
                DisplayText = $"{baseInfoJobs.UserName} đã tương tác bài viết của bạn",
                Link = link,
            };

            await _hubContext.Clients
                .Group($"user_{recipientUserId}")
                .SendAsync("NotificationReceived", dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send realtime notification to user {RecipientUserId}", recipientUserId);
        }
    }
}
