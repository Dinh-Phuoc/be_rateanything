using Modules.Posts.Models;
using Modules.Posts.DTOs;
using Shared.Common;
using Shared.Provider;
using Shared.Responses;

namespace Modules.Posts.Interfaces;

public interface IPostService
{
    Task<BaseResponse<Guid>> CreatePostAsync(CreatePostDto post, AuthInfo authInfo);
    Task<BaseResponse> GetPostByIdAsync(Guid id, AuthInfo? authInfo);
    Task<BaseResponse> GetPostsAsync(ClientQuery query, AuthInfo? authInfo);
    Task<BaseResponse> ReactAsync(Guid postId, ReactToPostDto reactionType, AuthInfo authInfo);
    Task<BaseResponse> BookmarkPostAsync(Guid postId, bool isBookmarked, AuthInfo authInfo);
    Task<BaseResponse> GetBookmarksAsync(ClientQuery query, AuthInfo authInfo);
    Task<BaseResponse> GetPostCommentsAsync(Guid postId, ClientQuery clientQuery, AuthInfo authInfo);
    Task<BaseResponse> GetRepliesByParentCommentIdAsync(Guid parentCommentId, ClientQuery clientQuery, AuthInfo authInfo);
    Task<BaseResponse> CreatePostCommentAsync(Guid postId, CreatePostCommentDto comment, AuthInfo authInfo);
    Task<BaseResponse> DeletePostCommentAsync(Guid commentId, AuthInfo authInfo);
    Task<BaseResponse> ReactToCommentAsync(Guid commentId, ReactToCommentDto dto, AuthInfo authInfo, CancellationToken ct = default);
    Task<BaseResponse> MarkPostViewedAsync(Guid postId, AuthInfo authInfo);
    Task<BaseResponse> UpdatePostAsync(Post post, AuthInfo authInfo);
    Task<BaseResponse> DeletePostAsync(Guid id, AuthInfo authInfo);
}