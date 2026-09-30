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

namespace Modules.Posts.Services;

public class PostService : IPostService
{
    private readonly AppDbContext _context;
    private readonly ILogger<PostService> _logger;

    public PostService(
        AppDbContext context,
        ILogger<PostService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<BaseResponse> CreatePostAsync(CreatePostDto dto, AuthInfo authInfo)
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

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            return ApiResponse.Success("Đăng bài viết thành công");
        }
        catch (DbException dbException)
        {
            _logger.LogError(dbException, "Error creating post");
            return ApiResponse.Error("Có lỗi xảy ra, vui lòng thử lại sau", dbException.ErrorCode);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error creating post");
            return ApiResponse.Error("Có lỗi xảy ra, vui lòng thử lại sau", 500);
        }
    }

    public async Task<BaseResponse> GetPostsAsync(
    ClientQuery clientQuery,
    AuthInfo authInfo)
    {
        try
        {
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);

            var posts = _context.Posts.AsNoTracking();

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

            // Cursor
            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<PostCursor>(
                    clientQuery.Cursor
                );

                if (cursor is null)
                {
                    return ApiResponse.Error("Cursor không hợp lệ");
                }

                posts = posts.Where(post =>
                    post.CreatedAt < cursor.CreatedAt
                    ||
                    (
                        post.CreatedAt == cursor.CreatedAt
                        && post.Id < cursor.Id
                    )
                );
            }

            var query = posts
                .OrderByDescending(post => post.CreatedAt)
                .ThenByDescending(post => post.Id)
                .Take(pageSize + 1)
                .AsSplitQuery()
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
                        post.Author.FullName,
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

                    MyReaction = post.Reactions
                        .Where(reaction =>
                            reaction.UserId == authInfo.CurrentUser.Id)
                        .Select(reaction =>
                            (ReactionType?)reaction.Type)
                        .FirstOrDefault(),

                    IsBookmarked = post.Bookmarks
                        .Any(bookmark =>
                            bookmark.UserId == authInfo.CurrentUser.Id),
                });

            var postsResult = await query.ToListAsync();

            var hasNextPage = postsResult.Count > pageSize;

            if (hasNextPage)
            {
                postsResult = postsResult
                    .Take(pageSize)
                    .ToList();
            }

            string? nextCursor = null;

            if (hasNextPage && postsResult.Count > 0)
            {
                var lastPost = postsResult[^1];

                nextCursor = CursorHelper.Encode(
                    new PostCursor(
                        lastPost.CreatedAt,
                        lastPost.Id
                    )
                );
            }

            return ApiResponse.CursorPaginated(
                postsResult,
                nextCursor,
                hasNextPage
            );
        }
        catch (DbException exception)
        {
            _logger.LogError(
                exception,
                "DbException while getting posts"
            );

            return ApiResponse.Error(
                "Có lỗi xảy ra, vui lòng thử lại sau"
            );
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Error getting posts"
            );

            return ApiResponse.Error(
                "Có lỗi xảy ra, vui lòng thử lại sau"
            );
        }
    }

    public async Task<BaseResponse> GetPostsPublicAsync(ClientQuery clientQuery)
    {
        try
        {
            var pageSize = Math.Clamp(clientQuery.PageSize, 1, 50);

            var posts = _context.Posts
                .AsNoTracking()
                .AsQueryable();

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

            // Cursor
            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<PostCursor>(
                    clientQuery.Cursor
                );

                if (cursor is null)
                {
                    return ApiResponse.Error(
                        "Cursor không hợp lệ"
                    );
                }

                posts = posts.Where(post =>
                    post.CreatedAt < cursor.CreatedAt
                    ||
                    (
                        post.CreatedAt == cursor.CreatedAt
                        && post.Id < cursor.Id
                    )
                );
            }

            var query = posts
                .OrderByDescending(post => post.CreatedAt)
                .ThenByDescending(post => post.Id)
                .Take(pageSize + 1)
                .AsSplitQuery()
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
                        post.Author.FullName,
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
                });

            var postsResult = await query.ToListAsync();

            var hasNextPage = postsResult.Count > pageSize;

            if (hasNextPage)
            {
                postsResult = postsResult
                    .Take(pageSize)
                    .ToList();
            }

            string? nextCursor = null;

            if (hasNextPage && postsResult.Count > 0)
            {
                var lastPost = postsResult[^1];

                nextCursor = CursorHelper.Encode(
                    new PostCursor(
                        lastPost.CreatedAt,
                        lastPost.Id
                    )
                );
            }

            return ApiResponse.CursorPaginated(
                postsResult,
                nextCursor,
                hasNextPage
            );
        }
        catch (DbException exception)
        {
            _logger.LogError(
                exception,
                "DbException while getting posts"
            );

            return ApiResponse.Error(
                "Có lỗi xảy ra, vui lòng thử lại sau"
            );
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Error getting posts"
            );

            return ApiResponse.Error(
                "Có lỗi xảy ra, vui lòng thử lại sau"
            );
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
            if (post is null) return ApiResponse.NotFound("Không tìm thấy bài viết");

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

            return ApiResponse.Success();
        }
        catch (DbException exception)
        {
            _logger.LogError(exception, "DbException while reacting to post");
            return ApiResponse.Error("Có lỗi xảy ra, vui lòng thử lại sau");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Error reacting to post");
            return ApiResponse.Error("Có lỗi xảy ra, vui lòng thử lại sau");
            throw;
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

    public async Task<ReadResponse<Post>> GetLatestPostsAsync(int limit = 10, int page = 1)
    {
        throw new NotImplementedException();
    }
}