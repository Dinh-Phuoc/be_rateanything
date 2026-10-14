using Shared.Common;
using Shared.Responses;
using Shared.Provider;

namespace Modules.Notifications.Interfaces;

public interface INotificationService
{
    Task<BaseResponse> GetNotificationsAsync(AuthInfo authInfo, ClientQuery query);
    Task<BaseResponse> GetUnreadCountAsync(AuthInfo authInfo);
    Task<BaseResponse> MarkAsReadAsync(AuthInfo authInfo, Guid notificationId);
    Task<BaseResponse> MarkAllAsReadAsync(AuthInfo authInfo);
}
