using System.Data.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Modules.AppUsers.DTOs;
using Modules.AppUsers.Interfaces;
using Modules.AppUsers.Models;
using Modules.Posts.Models;
using Shared.Common;
using Shared.Provider;
using Shared.Responses;
using Shared.Helpers;
using Shared.Helpers.CursorType;
using ReactionType = Modules.Posts.Models.ReactionType;
using AppDbContext = Shared.Data.AppDbContext;

namespace Modules.AppUsers.Services;

public class AppUserService : IAppUserService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _context;
    private readonly ILogger<AppUserService> _logger;

    public AppUserService(
        UserManager<AppUser> userManager,
        AppDbContext context,
        ILogger<AppUserService> logger)
    {
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    public async Task<BaseResponse> GetProfileAsync(AuthInfo authInfo, string? userId)
    {
        try
        {
            var query = from u in _userManager.Users
                        where u.Id == (userId ?? authInfo.CurrentUser.Id)
                        select new ProfileResponseDto
                        {
                            Id = u.Id,
                            UserName = u.UserName!,
                            Email = u.Email!,
                            CreatedAt = u.CreatedAt,
                            AvatarUrl = u.AvatarUrl!,
                        };

            var profile = await query.SingleOrDefaultAsync();

            if (profile is null)
            {
                _logger.LogError("User not found");
                return ApiResponse.NotFound<BaseResponse>("Không tìm thấy thông tin tài khoản hợp lệ");
            }

            return ApiResponse.Success(new ProfileResponseDto
            {
                Id = profile.Id,
                UserName = !string.IsNullOrEmpty(profile.UserName) ? profile.UserName : "Test User",
                Email = profile.Email,
                CreatedAt = profile.CreatedAt,
                AvatarUrl = profile.AvatarUrl,
            });
        }
        catch (DbException ex)
        {
            _logger.LogError("Failed to get profile with database error: {Exception}", ex);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi khi lấy thông tin tài khoản, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> GetUserProfileAsync(AuthInfo authInfo, string userId)
    {
        try
        {
            var currentUserId = authInfo.CurrentUser.Id;
            Console.WriteLine("==== currentUserId: {0}", currentUserId);
            var user = await _userManager.Users
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.Email,
                    u.CreatedAt,
                    u.AvatarUrl,
                })
                .FirstOrDefaultAsync();

            if (user is null)
            {
                return ApiResponse.NotFound<BaseResponse>("Không tìm thấy người dùng");
            }

            // Get follow stats
            var followersCount = await _context.UserFollows
                .Where(f => f.FollowingId == userId)
                .CountAsync();

            var followingCount = await _context.UserFollows
                .Where(f => f.FollowerId == userId)
                .CountAsync();

            var isFollowing = currentUserId != userId && await _context.UserFollows
                .AnyAsync(f => f.FollowerId == currentUserId && f.FollowingId == userId);

            // Get posts count
            var postsCount = await _context.Posts
                .Where(p => p.AuthorId == userId)
                .CountAsync();

            return ApiResponse.Success(new UserProfileDto
            {
                Id = user.Id,
                UserName = user.UserName ?? "User",
                Email = user.Email ?? "",
                CreatedAt = user.CreatedAt,
                AvatarUrl = user.AvatarUrl ?? "",
                FollowersCount = followersCount,
                FollowingCount = followingCount,
                IsFollowing = isFollowing,
                PostsCount = postsCount,
            });
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting user profile {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user profile {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> FollowUserAsync(AuthInfo authInfo, string followingId)
    {
        try
        {
            var followerId = authInfo.CurrentUser.Id;

            if (followerId == followingId)
            {
                return ApiResponse.Error<BaseResponse>("Không thể tự theo dõi chính mình");
            }

            var existingFollow = await _context.UserFollows
                .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FollowingId == followingId);

            if (existingFollow is not null)
            {
                return ApiResponse.Success("Đã theo dõi người này trước đó");
            }

            var follow = new UserFollow
            {
                Id = Guid.NewGuid(),
                FollowerId = followerId,
                FollowingId = followingId,
                CreatedAt = DateTime.UtcNow,
            };

            _context.UserFollows.Add(follow);
            await _context.SaveChangesAsync();

            return ApiResponse.Success("Theo dõi thành công");
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while following user {FollowingId}", followingId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while following user {FollowingId}", followingId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> UnfollowUserAsync(AuthInfo authInfo, string followingId)
    {
        try
        {
            var followerId = authInfo.CurrentUser.Id;

            var follow = await _context.UserFollows
                .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FollowingId == followingId);

            if (follow is null)
            {
                return ApiResponse.NotFound<BaseResponse>("Chưa theo dõi người này");
            }

            _context.UserFollows.Remove(follow);
            await _context.SaveChangesAsync();

            return ApiResponse.Success("Hủy theo dõi thành công");
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while unfollowing user {FollowingId}", followingId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while unfollowing user {FollowingId}", followingId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> GetFollowersAsync(AuthInfo authInfo, string userId, ClientQuery clientQuery)
    {
        try
        {
            var currentUserId = authInfo.CurrentUser.Id;
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);

            var query = _context.UserFollows
                .Where(f => f.FollowingId == userId)
                .AsNoTracking();

            // Cursor pagination
            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<UserFollowCursor>(clientQuery.Cursor);
                if (cursor is null)
                {
                    return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");
                }

                query = query.Where(f => f.CreatedAt < cursor.CreatedAt
                    || (f.CreatedAt == cursor.CreatedAt && f.Id.CompareTo(cursor.Id) < 0));
            }

            var projected = query
                .OrderByDescending(f => f.CreatedAt)
                .ThenByDescending(f => f.Id)
                .Select(f => new FollowerDto
                {
                    Id = f.Follower.Id,
                    UserName = f.Follower.UserName ?? "User",
                    AvatarUrl = f.Follower.AvatarUrl ?? "",
                    IsFollowing = currentUserId != f.Follower.Id && _context.UserFollows
                        .Any(fw => fw.FollowerId == currentUserId && fw.FollowingId == f.Follower.Id),
                });

            var page = await CursorHelper.BuildCursorPaginateAsync(
                projected, pageSize,
                last => new UserFollowCursor(Guid.Parse(last.Id), last.UserName, last.AvatarUrl, DateTime.UtcNow));

            // Get total count
            var total = await query.CountAsync();

            return ApiResponse.CursorPaginated(page.Items, page.NextCursor, page.HasNextPage, total);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting followers for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting followers for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> GetFollowingAsync(AuthInfo authInfo, string userId, ClientQuery clientQuery)
    {
        try
        {
            var currentUserId = authInfo.CurrentUser.Id;
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);

            var query = _context.UserFollows
                .Where(f => f.FollowerId == userId)
                .AsNoTracking();

            // Cursor pagination
            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<UserFollowCursor>(clientQuery.Cursor);
                if (cursor is null)
                {
                    return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");
                }

                query = query.Where(f => f.CreatedAt < cursor.CreatedAt
                    || (f.CreatedAt == cursor.CreatedAt && f.Id.CompareTo(cursor.Id) < 0));
            }

            var projected = query
                .OrderByDescending(f => f.CreatedAt)
                .ThenByDescending(f => f.Id)
                .Select(f => new FollowerDto
                {
                    Id = f.Following.Id,
                    UserName = f.Following.UserName ?? "User",
                    AvatarUrl = f.Following.AvatarUrl ?? "",
                    IsFollowing = currentUserId != f.Following.Id && _context.UserFollows
                        .Any(fw => fw.FollowerId == currentUserId && fw.FollowingId == f.Following.Id),
                });

            var page = await CursorHelper.BuildCursorPaginateAsync(
                projected, pageSize,
                last => new UserFollowCursor(Guid.Parse(last.Id), last.UserName, last.AvatarUrl, DateTime.UtcNow));

            // Get total count
            var total = await query.CountAsync();

            return ApiResponse.CursorPaginated(page.Items, page.NextCursor, page.HasNextPage, total);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting following for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting following for user {UserId}", userId);
            return ApiResponse.Error<BaseResponse>("Đã xảy ra lỗi, vui lòng thử lại sau");
        }
    }
}