using Microsoft.AspNetCore.SignalR;
using Modules.Notifications.DTOs;
using Modules.Notifications.Hubs;
using Modules.Notifications.Models;

namespace Shared.Hub;

public class NotificationHubSender : INotificationHubSender
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationHubSender> _logger;

    public NotificationHubSender(IHubContext<NotificationHub> hubContext, ILogger<NotificationHubSender> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SendNotificationAsync(string userId, Notification notification)
    {
        try
        {
            var dto = new NotificationDto
            {
                Id = notification.Id,
                ActorUserId = notification.ActorUserId,
                ActorUserName = notification.ActorUser?.UserName ?? "Unknown",
                ActorAvatarUrl = notification.ActorUser?.AvatarUrl,
                Type = notification.Type,
                Metadata = notification.Metadata,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
            };

            await _hubContext.Clients
                .Group($"user_{userId}")
                .SendAsync("NotificationReceived", dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send realtime notification to user {UserId}", userId);
        }
    }
}
