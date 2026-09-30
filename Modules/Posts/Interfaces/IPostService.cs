using Modules.Posts.Models;
using Modules.Posts.DTOs;
using Shared.Common;
using Shared.Provider;
using Shared.Responses;

namespace Modules.Posts.Interfaces;

public interface IPostService
{
    Task<BaseResponse> CreatePostAsync(CreatePostDto post, AuthInfo authInfo);
    Task<BaseResponse> GetPostsPublicAsync(ClientQuery query);
    Task<BaseResponse> GetPostsAsync(ClientQuery query, AuthInfo authInfo);
    Task<BaseResponse> ReactAsync(Guid postId, ReactToPostDto reactionType, AuthInfo authInfo);
    Task<BaseResponse> UpdatePostAsync(Post post, AuthInfo authInfo);
    Task<BaseResponse> DeletePostAsync(Guid id, AuthInfo authInfo);
    Task<ReadResponse<Post>> GetLatestPostsAsync(int limit = 10, int page = 1);
}