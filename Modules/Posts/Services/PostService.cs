using Shared.Data;
using Modules.Posts.Interfaces;
using Modules.Posts.Models;
using Shared.Provider;
using Shared.Responses;
using System.Data.Common;
using Shared.Common;
using Microsoft.EntityFrameworkCore;
using Modules.Posts.DTOs;
using Shared.Helpers;
using Shared.Helpers.CursorType;
using Modules.Notifications.Models;
using Shared.BackgroundJobs;
using System.Text.Json;
using MySqlConnector;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Modules.Posts.Services;

public class PostService : IPostService
{
    private readonly AppDbContext _context;
    private readonly ILogger<PostService> _logger;
    private readonly INotificationQueue? _notificationQueue;

    public PostService(
        AppDbContext context,
        ILogger<PostService> logger,
        INotificationQueue? notificationQueue = null)
    {
        _context = context;
        _logger = logger;
        _notificationQueue = notificationQueue;
    }

    public async Task<BaseResponse<Guid>> CreatePostAsync(CreatePostDto dto, AuthInfo authInfo)
    {
        try
        {
            Guid postId = Guid.NewGuid();

            var post = new Post
            {
                Id = postId,
                AuthorId = authInfo.CurrentUser.Id,
                Content = dto.Content,
                Rating = dto.Rating
            };

            if (dto.Links is not null && dto.Links.Count > 0)
            {
                foreach (var link in dto.Links)
                {
                    post.Links.Add(new PostLink
                    {
                        Id = Guid.NewGuid(),
                        PostId = postId,
                        Url = link.Url,
                        Type = link.Type,
                    });
                }
            }

            if (dto.Images is not null && dto.Images.Count > 0)
            {
                foreach (var image in dto.Images)
                {
                    post.Images.Add(new PostImage
                    {
                        Id = Guid.NewGuid(),
                        PostId = postId,
                        Url = image.Url,
                        PublicId = image.PublicId,
                        Width = image.Width,
                        Height = image.Height
                    });
                }
            }

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            return ApiResponse.Success(post.Id, "Đăng bài viết thành công");
        }
        catch (DbException dbException)
        {
            _logger.LogError(dbException, "Error creating post");
            return ApiResponse.Error<BaseResponse<Guid>>("Có lỗi xảy ra, vui lòng thử lại sau", dbException.ErrorCode);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error creating post");
            return ApiResponse.Error<BaseResponse<Guid>>("Có lỗi xảy ra, vui lòng thử lại sau", 400);
        }
    }

    public async Task<BaseResponse> GetPostByIdAsync(
    Guid id,
    AuthInfo? authInfo)
    {
        try
        {
            var userId = authInfo?.CurrentUser?.Id;

            var post = await _context.Posts
                .AsNoTracking()
                .AsSplitQuery()
                .Where(post => post.Id == id)
                .Select(post => new
                {
                    post.Id,
                    post.Content,
                    post.Rating,
                    post.LikeCount,
                    post.DislikeCount,
                    post.CommentCount,
                    post.CreatedAt,

                    Author = new
                    {
                        post.Author.Id,
                        post.Author.UserName,
                        post.Author.AvatarUrl
                    },

                    Images = post.Images
                        .Select(image => new
                        {
                            image.Url,
                            image.PublicId,
                            image.Width,
                            image.Height
                        })
                        .ToList(),

                    Links = post.Links
                        .Select(link => new
                        {
                            link.Url,
                            link.Type
                        })
                        .ToList(),

                    MyReaction = userId == null
                        ? null
                        : post.Reactions
                            .Where(reaction => reaction.UserId == userId)
                            .Select(reaction => (ReactionType?)reaction.Type)
                            .FirstOrDefault(),

                    IsBookmarked = userId != null &&
                        post.Bookmarks
                            .Any(bookmark => bookmark.UserId == userId)
                })
                .FirstOrDefaultAsync();

            if (post is null)
            {
                return ApiResponse.NotFound<BaseResponse>(
                    "Không tìm thấy bài viết"
                );
            }

            return ApiResponse.Success(post);
        }
        catch (DbException exception)
        {
            _logger.LogError(
                exception,
                "DbException while getting post by id {PostId}",
                id
            );

            return ApiResponse.Error<BaseResponse>(
                "Có lỗi xảy ra, vui lòng thử lại sau",
                exception.ErrorCode
            );
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Error getting post by id {PostId}",
                id
            );

            return ApiResponse.Error<BaseResponse>(
                "Có lỗi xảy ra, vui lòng thử lại sau",
                400
            );
        }
    }

    public async Task<BaseResponse> GetPostsAsync(ClientQuery clientQuery, AuthInfo? authInfo)
    {
        try
        {
            string? userId = authInfo?.CurrentUser?.Id;
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);
            var posts = _context.Posts.AsNoTracking();
            var parsedQuery = ClientQueryParser.ParseQuery(clientQuery.Query);
            if (parsedQuery.Count() > 0)
            {
                var filterExpression = ClientQueryParser.BuildFilterExpression<Post>(parsedQuery);
                posts = posts.Where(filterExpression);
            }

            // Search
            if (!string.IsNullOrWhiteSpace(clientQuery.Search))
            {
                var search = clientQuery.Search.Trim();

                posts = posts.Where(post =>
                    EF.Functions.Like(
                        post.Content,
                        $"%{search}%"
                    ));
            }

            // Get viewed post IDs for authenticated user
            HashSet<Guid>? viewedPostIds = null;
            if (userId != null)
            {
                viewedPostIds = (await _context.PostViews
                    .Where(v => v.UserId == userId)
                    .Select(v => v.PostId)
                    .ToListAsync())
                    .ToHashSet();
            }

            // Cursor với view status (PostFeedCursor)
            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<PostFeedCursor>(clientQuery.Cursor);

                if (cursor is null)
                {
                    return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");
                }

                // Lọc posts theo cursor với thứ tự: IsViewed ASC, CreatedAt DESC, Id DESC
                posts = posts.Where(post =>
                    // Tính IsViewed cho mỗi post
                    viewedPostIds != null && viewedPostIds.Contains(post.Id)
                        ? post.CreatedAt < cursor.CreatedAt ||
                          (post.CreatedAt == cursor.CreatedAt && post.Id < cursor.Id) ||
                          (post.CreatedAt == cursor.CreatedAt && post.Id == cursor.Id && true)
                        : post.CreatedAt < cursor.CreatedAt ||
                          (post.CreatedAt == cursor.CreatedAt && post.Id < cursor.Id) ||
                          (post.CreatedAt == cursor.CreatedAt && post.Id == cursor.Id && cursor.IsViewed)
                );
            }

            // Thêm IsViewed column và sắp xếp: unviewed trước (IsViewed=false=0, viewed=true=1)
            var query = posts
                .Select(post => new PostResponseDto
                {
                    Id = post.Id,
                    Content = post.Content,
                    Rating = post.Rating,
                    LikeCount = post.LikeCount,
                    DislikeCount = post.DislikeCount,
                    CommentCount = post.CommentCount,
                    CreatedAt = post.CreatedAt,

                    Author = new UserResponseDto
                    {
                        Id = post.Author.Id,
                        UserName = post.Author.UserName!,
                        AvatarUrl = post.Author.AvatarUrl
                    },

                    Images = post.Images
                        .Select(image => new ImageResponseDto
                        {
                            Url = image.Url,
                            PublicId = image.PublicId,
                            Width = image.Width,
                            Height = image.Height
                        })
                        .ToList(),

                    Links = post.Links
                        .Select(link => new LinkResponseDto
                        {
                            Url = link.Url,
                            Type = link.Type,
                            Id = link.Id
                        })
                        .ToList(),

                    MyReaction = userId != null ? post.Reactions
                        .Where(reaction =>
                            reaction.UserId == userId)
                        .Select(reaction =>
                            (ReactionType?)reaction.Type)
                        .FirstOrDefault() : null,

                    IsBookmarked = userId != null && post.Bookmarks
                        .Any(bookmark => bookmark.UserId == userId),

                    // Thêm flag để sort
                    IsViewed = viewedPostIds != null && viewedPostIds.Contains(post.Id)
                });

            // Sort: unviewed (false=0) trước, viewed (true=1) sau
            var sortedQuery = query
                .OrderBy(post => post.IsViewed) // false=0, true=1 → unviewed trước
                .ThenByDescending(post => post.CreatedAt)
                .ThenByDescending(post => post.Id);

            var resultList = await sortedQuery.Take(pageSize + 1).ToListAsync();

            var total = await sortedQuery.CountAsync();

            var hasNextPage = resultList.Count > pageSize;

            if (hasNextPage)
            {
                resultList = resultList.Take(pageSize).ToList();
            }

            string? nextCursor = null;

            if (hasNextPage && resultList.Count > 0)
            {
                var lastPost = resultList[^1];
                nextCursor = CursorHelper.Encode(new PostFeedCursor(
                    lastPost.IsViewed ?? false,
                    lastPost.CreatedAt,
                    lastPost.Id
                ));
            }

            // Remove IsViewed từ response
            var responseItems = resultList.Select(post => new
            {
                post.Id,
                post.Content,
                post.Rating,
                post.LikeCount,
                post.DislikeCount,
                post.CommentCount,
                post.CreatedAt,
                post.Author,
                post.Images,
                post.Links,
                post.MyReaction,
                post.IsBookmarked,
            }).ToList();

            return ApiResponse.CursorPaginated(responseItems, nextCursor, hasNextPage, total);
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while getting posts");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error getting posts");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> ReactAsync(Guid postId, ReactToPostDto dto, AuthInfo authInfo)
    {
        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            string userId = authInfo.CurrentUser.Id;
            ReactionType type = dto.ReactionType;
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post is null) return ApiResponse.NotFound<BaseResponse>("Không tìm thấy bài viết");

            var existing = await _context.PostReactions
                .FirstOrDefaultAsync(r => r.PostId == postId && r.UserId == userId);

            if (existing is null)
            {
                // Tình huống 1 — chưa react, tạo mới
                _context.PostReactions.Add(new PostReaction
                {
                    Id = Guid.NewGuid(),
                    PostId = postId,
                    UserId = userId,
                    Type = type,
                });
                if (type == ReactionType.Like) post.LikeCount++; else post.DislikeCount++;
            }
            else if (existing.Type == type)
            {
                // Tình huống 2 — bấm lại cùng loại -> toggle off
                _context.PostReactions.Remove(existing);
                if (type == ReactionType.Like) post.LikeCount--; else post.DislikeCount--;
            }
            else
            {
                // Tình huống 3 — đổi loại reaction
                existing.Type = type;
                if (type == ReactionType.Like) { post.LikeCount++; post.DislikeCount--; }
                else { post.DislikeCount++; post.LikeCount--; }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Enqueue notification job for post author (only when reaction is added, not removed)
            if (existing is null && _notificationQueue != null)
            {
                var notificationType = type == ReactionType.Like
                    ? NotificationType.LikePost
                    : NotificationType.DislikePost;
                _ = _notificationQueue.EnqueueAsync(
                    new CreateNotificationJob(
                        new BaseInfoJobs
                        {
                            UserId = userId,
                            UserName = authInfo.CurrentUser.UserName!,
                            UserAvatarUrl = authInfo.CurrentUser.AvatarUrl!
                        },
                        postId,
                        null,
                        notificationType
                    ));
            }

            return ApiResponse.Success();
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while reacting to post");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error reacting to post");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
            throw;
        }
    }

    public async Task<BaseResponse> BookmarkPostAsync(Guid postId, bool isBookmarked, AuthInfo authInfo)
    {
        try
        {
            string userId = authInfo.CurrentUser.Id;
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post is null) return ApiResponse.NotFound<BaseResponse>("Không tìm thấy bài viết");

            var existing = await _context.Bookmarks.FirstOrDefaultAsync(b => b.PostId == postId && b.UserId == userId);

            if (existing is not null)
            {
                if (isBookmarked) return ApiResponse.Empty();
                _context.Bookmarks.Remove(existing);
            }
            else
            {
                if (!isBookmarked) return ApiResponse.Empty();
                _context.Bookmarks.Add(new Bookmark
                {
                    Id = Guid.NewGuid(),
                    PostId = postId,
                    UserId = userId,
                });
            }

            await _context.SaveChangesAsync();

            return ApiResponse.Success();
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while bookmarking post");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error bookmarking post");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
            throw;
        }
    }

    public async Task<BaseResponse> GetBookmarksAsync(ClientQuery clientQuery, AuthInfo authInfo)
    {
        try
        {
            string userId = authInfo.CurrentUser.Id;
            var bookmarks = _context.Bookmarks.Where(b => b.UserId == userId).AsNoTracking();

            // Search
            if (!string.IsNullOrWhiteSpace(clientQuery.Search))
            {
                var search = clientQuery.Search.Trim();
                bookmarks = bookmarks.Where(b =>
                    EF.Functions.Like(
                        b.Post.Content,
                        $"%{search}%"
                    ) ||
                    EF.Functions.Like(
                        b.Post.Author.UserName,
                        $"%{search}%"
                    ));
            }

            // Cursor
            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<BookmarkCursor>(clientQuery.Cursor);
                if (cursor is null)
                {
                    return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");
                }
            }

            var total = await bookmarks.CountAsync();

            var query = bookmarks
                .OrderByDescending(b => b.CreatedAt)
                .ThenByDescending(b => b.Id)
                .Take(clientQuery.PageSize + 1)
                .AsSplitQuery()
                .Select(b => new PostResponseDto

                {
                    Id = b.Post.Id,
                    Content = b.Post.Content,
                    Rating = b.Post.Rating,
                    LikeCount = b.Post.LikeCount,
                    DislikeCount = b.Post.DislikeCount,
                    CommentCount = b.Post.CommentCount,
                    CreatedAt = b.Post.CreatedAt,

                    Author = new UserResponseDto
                    {
                        Id = b.Post.Author.Id,
                        UserName = b.Post.Author.UserName!,
                        AvatarUrl = b.Post.Author.AvatarUrl
                    },

                    Images = b.Post.Images
                        .Select(image => new ImageResponseDto
                        {
                            Url = image.Url,
                            PublicId = image.PublicId,
                            Width = image.Width,
                            Height = image.Height
                        })
                        .ToList(),

                    Links = b.Post.Links
                        .Select(link => new LinkResponseDto
                        {
                            Url = link.Url,
                            Type = link.Type,
                            Id = link.Id
                        })
                        .ToList(),

                    MyReaction = userId != null ? b.Post.Reactions
                        .Where(reaction =>
                            reaction.UserId == userId)
                        .Select(reaction =>
                            (ReactionType?)reaction.Type)
                        .FirstOrDefault() : null,

                    IsBookmarked = true,
                }
                );

            var bookmarksResult = await query.ToListAsync();

            var hasNextPage = bookmarksResult.Count > clientQuery.PageSize;

            if (hasNextPage)
            {
                bookmarksResult = bookmarksResult.Take(clientQuery.PageSize).ToList();
            }

            string? nextCursor = null;

            if (hasNextPage && bookmarksResult.Count > 0)
            {
                var lastBookmark = bookmarksResult[^1];
                nextCursor = CursorHelper.Encode(new BookmarkCursor(lastBookmark.CreatedAt, lastBookmark.Id));
            }

            return ApiResponse.CursorPaginated(bookmarksResult, nextCursor, hasNextPage, total);
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while getting bookmarks");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error getting bookmarks");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }
    // Comments
    public async Task<BaseResponse> GetPostCommentsAsync(Guid postId, ClientQuery clientQuery, AuthInfo? authInfo)
    {
        try
        {
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);
            var currentUserId = authInfo?.CurrentUser.Id ?? "";

            var query = _context.PostComments
                .Where(c => c.PostId == postId && c.ParentId == null)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<PostCursor>(clientQuery.Cursor);
                if (cursor is null) return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");

                query = query.Where(c => c.CreatedAt < cursor.CreatedAt
                    || (c.CreatedAt == cursor.CreatedAt && c.Id < cursor.Id));
            }

            var projected = query
                // Sort by likes descending, then by newest first
                .OrderByDescending(c => c.LikesCount)
                .ThenByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .Select(c => new CommentResponseDto
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    Rating = c.Rating,
                    ReplyCount = c.RepliesCount,
                    PostId = c.PostId,
                    LikeCount = c.LikesCount,
                    DislikeCount = c.DislikesCount,
                    MyReaction = c.Reactions
                        .Where(r => r.UserId == currentUserId)
                        .Select(r => (int?)r.Type)
                        .FirstOrDefault(),
                    Author = new AuthorDto
                    {
                        Id = c.User.Id,
                        UserName = c.User.UserName!,
                        AvatarUrl = c.User.AvatarUrl,
                    },
                });
            var total = await query.CountAsync();

            var page = await CursorHelper.BuildCursorPaginateAsync(
                projected, pageSize,
                last => new PostCursor(last.CreatedAt, last.Id));

            return ApiResponse.CursorPaginated(page.Items, page.NextCursor, page.HasNextPage, total);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting comments for post {PostId}", postId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting comments for post {PostId}", postId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }
    public async Task<BaseResponse> GetRepliesByParentCommentIdAsync(Guid parentCommentId, ClientQuery clientQuery, AuthInfo? authInfo)
    {
        try
        {
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);

            var query = _context.PostComments
                .Where(c => c.ParentId == parentCommentId)
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<PostCursor>(clientQuery.Cursor);
                if (cursor is null) return ApiResponse.Error<BaseResponse>("Cursor không hợp lệ");

                query = query.Where(c => c.CreatedAt < cursor.CreatedAt
                    || (c.CreatedAt == cursor.CreatedAt && c.Id < cursor.Id));
            }

            var projected = query
                .OrderBy(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .Select(c => new CommentResponseDto
                {
                    Id = c.Id,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    Rating = c.Rating,
                    ReplyCount = c.RepliesCount,
                    PostId = c.PostId,
                    Author = new AuthorDto
                    {
                        Id = c.User.Id,
                        UserName = c.User.UserName!,
                        AvatarUrl = c.User.AvatarUrl,
                    },
                });

            var total = await query.CountAsync();

            var page = await CursorHelper.BuildCursorPaginateAsync(
                projected, pageSize,
                last => new PostCursor(last.CreatedAt, last.Id));

            return ApiResponse.CursorPaginated(page.Items, page.NextCursor, page.HasNextPage, total);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "DbException while getting replies for parent comment {ParentCommentId}", parentCommentId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while getting replies for parent comment {ParentCommentId}", parentCommentId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }
    public async Task<BaseResponse> CreatePostCommentAsync(Guid postId, CreatePostCommentDto dto, AuthInfo authInfo)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post is null)
            {
                _logger.LogError("Post not found for postId: {PostId}", postId);
                return ApiResponse.NotFound<BaseResponse>("Không tìm thấy bài viết");
            }

            PostComment? parent = null;

            if (dto.ParentCommentId is not null)
            {
                parent = await _context.PostComments
                    .FirstOrDefaultAsync(c => c.Id == dto.ParentCommentId);

                if (parent is null)
                {
                    _logger.LogError("Parent comment not found for parentCommentId: {ParentCommentId}", dto.ParentCommentId);
                    return ApiResponse.NotFound<BaseResponse>("Không tìm thấy đánh giá gốc");
                }

                if (parent.ParentId is not null)
                {
                    _logger.LogError("Parent comment is not a root comment for parentCommentId: {ParentCommentId}", dto.ParentCommentId);
                    return ApiResponse.Error<BaseResponse>("Chỉ có thế trả lời đánh giá gốc");
                }

                // Chặn trường hợp client gửi ParentId của comment thuộc Post KHÁC
                if (parent.PostId != postId)
                {
                    _logger.LogError("Parent comment is not from the same post for parentCommentId: {ParentCommentId}", dto.ParentCommentId);
                    return ApiResponse.Error<BaseResponse>("Đánh giá gốc không thuộc bài viết này");
                }
            }

            var comment = new PostComment
            {
                Id = Guid.NewGuid(),
                PostId = postId,
                UserId = authInfo.CurrentUser.Id,
                ParentId = dto.ParentCommentId,
                Content = dto.Content,
                Rating = dto.Rating,
            };

            _context.PostComments.Add(comment);

            if (parent is not null)
            {
                parent.RepliesCount++;
            }

            post.CommentCount++; // tính cả comment gốc lẫn reply — xem điểm cần xác nhận ở trên

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // Enqueue notification job
            if (_notificationQueue != null)
            {
                // If this is a reply to a comment, use ReplyToComment notification type
                if (parent != null)
                {
                    _ = _notificationQueue.EnqueueAsync(
                        new CreateNotificationJob(
                            new BaseInfoJobs
                            {
                                UserId = authInfo.CurrentUser.Id,
                                UserName = authInfo.CurrentUser.UserName!,
                                UserAvatarUrl = authInfo.CurrentUser.AvatarUrl!
                            },
                            postId,
                            comment.Id,
                            NotificationType.ReplyToComment,
                            parent.UserId  // Pass parent comment author ID
                        ));
                }
                else
                {
                    _ = _notificationQueue.EnqueueAsync(
                        new CreateNotificationJob(
                            new BaseInfoJobs
                            {
                                UserId = authInfo.CurrentUser.Id,
                                UserName = authInfo.CurrentUser.UserName!,
                                UserAvatarUrl = authInfo.CurrentUser.AvatarUrl!
                            },
                            postId,
                            comment.Id,
                            NotificationType.CommentOnPost
                        ));
                }
            }

            var response = new CommentResponseDto
            {
                Id = comment.Id,
                Content = comment.Content,
                CreatedAt = comment.CreatedAt,
                Rating = comment.Rating,
                ReplyCount = comment.RepliesCount,
                PostId = postId,
                Author = new AuthorDto
                {
                    Id = authInfo.CurrentUser.Id,
                    UserName = authInfo.CurrentUser.UserName!,
                    AvatarUrl = authInfo.CurrentUser.AvatarUrl,
                }
            };

            return ApiResponse.Success(response, parent is null ? "Bình luận thành công" : "Trả lời bình luận thành công");
        }
        catch (DbException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "DbException while creating comment for post {PostId}", postId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error while creating comment for post {PostId}", postId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }
    public async Task<BaseResponse> DeletePostCommentAsync(Guid commentId, AuthInfo authInfo)
    {
        var comment = await _context.PostComments
            .FirstOrDefaultAsync(c => c.Id == commentId);

        if (comment is null) return ApiResponse.NotFound<BaseResponse>("Không tìm thấy bình luận");
        if (comment.UserId != authInfo.CurrentUser.Id) return ApiResponse.Forbidden<BaseResponse>();

        comment.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ApiResponse.Success("Xoá bình luận thành công");
    }

    public async Task<BaseResponse> MarkPostViewedAsync(Guid postId, AuthInfo authInfo)
    {
        try
        {
            string userId = authInfo.CurrentUser.Id;

            // Check post exists and not deleted
            var postExists = await _context.Posts
                .AnyAsync(p => p.Id == postId && p.DeletedAt == null);

            if (!postExists)
            {
                return ApiResponse.NotFound<BaseResponse>("Không tìm thấy bài viết");
            }

            // Check if already viewed (idempotent)
            var existingView = await _context.PostViews
                .FirstOrDefaultAsync(v => v.PostId == postId && v.UserId == userId);

            if (existingView != null)
            {
                // Already viewed - return success without creating duplicate
                return ApiResponse.Success();
            }

            // Create view record
            var postView = new PostView
            {
                Id = Guid.NewGuid(),
                PostId = postId,
                UserId = userId,
                ViewedAt = DateTime.UtcNow
            };

            _context.PostViews.Add(postView);
            await _context.SaveChangesAsync();

            return ApiResponse.Success();
        }
        catch (DbException exception)
        {
            // Handle duplicate key exception (race condition) - return success
            if (exception.InnerException?.Message.Contains("Duplicate") == true ||
                exception.InnerException?.Message.Contains("UNIQUE") == true)
            {
                return ApiResponse.Success();
            }

            _logger.LogError(exception, "DbException while marking post as viewed");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error while marking post as viewed");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> UpdatePostAsync(Post post, AuthInfo authInfo)
    {
        throw new NotImplementedException();
    }

    public async Task<BaseResponse> DeletePostAsync(Guid id, AuthInfo authInfo)
    {
        throw new NotImplementedException();
    }

    private const int MaxReactAttempts = 3;

    public async Task<BaseResponse> ReactToCommentAsync(
        Guid commentId,
        ReactToCommentDto dto,
        AuthInfo authInfo,
        CancellationToken ct = default)
    {
        var userId = authInfo.CurrentUser.Id;

        try
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    // null = xóa reaction, có giá trị = thêm/update reaction
                    return await SetReactionAsync(commentId, userId, dto.ReactionType.Value, ct);

                }
                catch (Exception ex) when (attempt < MaxReactAttempts && IsRetryable(ex))
                {
                    _context.ChangeTracker.Clear();
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while reacting to comment {CommentId}", commentId);
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra, vui lòng thử lại sau");
        }
    }

    private async Task<BaseResponse> SetReactionAsync(
    Guid commentId, string userId, CommentReactionType? target, CancellationToken ct)
    {
        await using var tx = await _context.Database.BeginTransactionAsync(ct);

        if (!await LockCommentAsync(tx, commentId, ct))
        {
            _logger.LogWarning("Comment not found for commentId: {CommentId}", commentId);
            return ApiResponse.NotFound<BaseResponse>("Không tìm thấy bình luận");
        }

        var existing = await _context.CommentReactions
            .FirstOrDefaultAsync(r => r.CommentId == commentId && r.UserId == userId, ct);

        if (existing?.Type == target || (existing is null && target is null))
            return ApiResponse.Success();          // idempotent, dispose tx sẽ rollback phần rỗng

        int likeDelta = 0, dislikeDelta = 0;
        if (existing is not null) Accumulate(existing.Type, -1, ref likeDelta, ref dislikeDelta);
        if (target is { } nw) Accumulate(nw, +1, ref likeDelta, ref dislikeDelta);

        if (existing is null)
        {
            _context.CommentReactions.Add(new CommentReaction
            {
                Id = Guid.NewGuid(),
                CommentId = commentId,
                UserId = userId,
                Type = target!.Value,
                CreatedAt = DateTime.UtcNow
            });
        }
        else if (target is null)
        {
            _context.CommentReactions.Remove(existing);
        }
        else
        {
            existing.Type = target.Value;
        }

        await _context.SaveChangesAsync(ct);

        await _context.PostComments
            .Where(c => c.Id == commentId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.LikesCount, c => c.LikesCount + likeDelta)
                .SetProperty(c => c.DislikesCount, c => c.DislikesCount + dislikeDelta), ct);

        await tx.CommitAsync(ct);
        return ApiResponse.Success();
    }

    private static void Accumulate(CommentReactionType type, int delta, ref int like, ref int dislike)
    {
        if (type == CommentReactionType.Like) like += delta;
        else dislike += delta;
    }

    private static bool IsRetryable(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is MySqlException mySql &&
                mySql.ErrorCode is MySqlErrorCode.LockDeadlock
                    or MySqlErrorCode.LockWaitTimeout)
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> LockCommentAsync(
        IDbContextTransaction tx, Guid commentId, CancellationToken ct)
    {
        // Lấy tên bảng/cột từ model để không lệch khi đổi mapping
        var entityType = _context.Model.FindEntityType(typeof(PostComment))!;
        var table = entityType.GetTableName()!;
        var storeObject = StoreObjectIdentifier.Table(table, entityType.GetSchema());

        string Column(string property) =>
            entityType.FindProperty(property)!.GetColumnName(storeObject)!;

        await using var cmd = _context.Database.GetDbConnection().CreateCommand();
        cmd.Transaction = tx.GetDbTransaction();   // bắt buộc: tham gia cùng transaction của EF
        cmd.CommandText = $"""
        SELECT 1
        FROM `{table}`
        WHERE `{Column(nameof(PostComment.Id))}` = @id
          AND `{Column(nameof(PostComment.DeletedAt))}` IS NULL
        FOR UPDATE
        """;

        var p = cmd.CreateParameter();
        p.ParameterName = "@id";
        p.Value = commentId;
        cmd.Parameters.Add(p);

        return await cmd.ExecuteScalarAsync(ct) is not null;
    }

}