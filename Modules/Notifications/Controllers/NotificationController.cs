using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Notifications.Interfaces;
using Shared.Common;
using Shared.Provider;

namespace Modules.Notifications.Controllers;

[ApiController]
[Route("notifications")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserProvider _currentUserProvider;

    public NotificationController(
        INotificationService notificationService,
        ICurrentUserProvider currentUserProvider)
    {
        _notificationService = notificationService;
        _currentUserProvider = currentUserProvider;
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications([FromQuery] GetNotificationsQuery query)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _notificationService.GetNotificationsAsync(userId, query);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _notificationService.GetUnreadCountAsync(userId);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid notificationId)
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _notificationService.MarkAsReadAsync(userId, notificationId);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = _currentUserProvider.AuthInfo.CurrentUser.Id;
        var result = await _notificationService.MarkAllAsReadAsync(userId);
        return StatusCode(result.StatusCode, result);
    }
}
