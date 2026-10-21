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
    public async Task<IActionResult> GetNotifications([FromQuery] ClientQuery clientQuery)
    {
        var result = await _notificationService.GetNotificationsAsync(_currentUserProvider.AuthInfo, clientQuery);
        return result.ToActionResult();
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var result = await _notificationService.GetUnreadCountAsync(_currentUserProvider.AuthInfo);
        return result.ToActionResult();
    }

    [HttpPut("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid notificationId)
    {
        var result = await _notificationService.MarkAsReadAsync(_currentUserProvider.AuthInfo, notificationId);
        return result.ToActionResult();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var result = await _notificationService.MarkAllAsReadAsync(_currentUserProvider.AuthInfo);
        return result.ToActionResult();
    }
}
