using Shared.Common;
using Shared.Responses;

namespace Modules.Notifications.Interfaces;

public interface INotificationService
{
    Task<BaseResponse> GetNotificationsAsync(string userId, GetNotificationsQuery query);
    Task<BaseResponse> GetUnreadCountAsync(string userId);
    Task<BaseResponse> MarkAsReadAsync(string userId, Guid notificationId);
    Task<BaseResponse> MarkAllAsReadAsync(string userId);
}
