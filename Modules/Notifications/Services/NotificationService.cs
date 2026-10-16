using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Modules.Notifications.DTOs;
using Modules.Notifications.Interfaces;
using Modules.Notifications.Models;
using Shared.Common;
using Shared.Data;
using Shared.Helpers;
using Shared.Helpers.CursorType;
using Shared.Responses;
using Shared.Provider;

namespace Modules.Notifications.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _context;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext context, ILogger<NotificationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<BaseResponse> GetNotificationsAsync(AuthInfo authInfo, ClientQuery query)
    {
        var userId = authInfo.CurrentUser.Id;
        try
        {
            var limit = Math.Clamp(query.PageSize, 1, 50);

            // Parse cursor
            NotificationCursor? cursor = null;
            if (!string.IsNullOrWhiteSpace(query.Cursor))
            {
                cursor = CursorHelper.Decode<NotificationCursor>(query.Cursor);
                if (cursor is null)
                {
                    return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");
                }
            }

            // Build query
            var baseQuery = _context.Notifications
                .AsNoTracking()
                .Where(n => n.RecipientUserId == userId);

            // Apply cursor filter
            IQueryable<Notification> orderedQuery;
            if (cursor is not null)
            {
                orderedQuery = baseQuery
                    .Where(n => n.CreatedAt < cursor.CreatedAt
                        || (n.CreatedAt == cursor.CreatedAt && n.Id < cursor.Id))
                    .OrderByDescending(n => n.CreatedAt)
                    .ThenByDescending(n => n.Id);
            }
            else
            {
                orderedQuery = baseQuery
                    .OrderByDescending(n => n.CreatedAt)
                    .ThenByDescending(n => n.Id);
            }

            // Project to DTOs for grouping
            var projected = orderedQuery
                .Select(n => new NotificationForGroupingDto
                {
                    Id = n.Id,
                    ActorUserId = n.ActorUserId,
                    ActorUserName = n.ActorUser!.UserName!,
                    ActorAvatarUrl = n.ActorUser.AvatarUrl,
                    Type = n.Type,
                    Metadata = n.Metadata,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                });

            // Use CursorHelper for pagination
            var page = await CursorHelper.BuildCursorPaginateAsync(
                projected, limit,
                last => new NotificationCursor(last.CreatedAt, last.Id));

            // Group notifications
            var grouped = NotificationGroupingHelper.GroupNotifications(page.Items);

            var total = await projected.CountAsync();

            return ApiResponse.CursorPaginated(grouped, page.NextCursor, page.HasNextPage, total);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting notifications for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting notifications for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> GetUnreadCountAsync(AuthInfo authInfo)
    {
        var userId = authInfo.CurrentUser.Id;
        try
        {
            var count = await _context.Notifications
                .AsNoTracking()
                .CountAsync(n => n.RecipientUserId == userId && !n.IsRead);

            return ApiResponse.Success(count);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting unread count for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> MarkAsReadAsync(AuthInfo authInfo, Guid notificationId)
    {
        var userId = authInfo.CurrentUser.Id;
        try
        {
            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == userId);

            if (notification is null)
            {
                return ApiResponse.NotFound<BaseResponse>("Không tìm thấy thông báo");
            }

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Marked notification {NotificationId} as read for user {UserId}", notificationId, userId);

            return ApiResponse.Success("Đã đánh dấu đã đọc");
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while marking notification {NotificationId} as read", notificationId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> MarkAllAsReadAsync(AuthInfo authInfo)
    {
        var userId = authInfo.CurrentUser.Id;
        try
        {
            var count = await _context.Notifications
                .Where(n => n.RecipientUserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));

            _logger.LogInformation("Marked {Count} notifications as read for user {UserId}", count, userId);

            return ApiResponse.Success($"Đã đánh dấu {count} thông báo là đã đọc");
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while marking all notifications as read for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }
}
