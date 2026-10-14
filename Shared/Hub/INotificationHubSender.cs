using Modules.Notifications.Models;

namespace Shared.Hub;

public interface INotificationHubSender
{
    Task SendNotificationAsync(string recipientUserId, BaseInfoJobs baseInfoJobs, Notification notification);
}
