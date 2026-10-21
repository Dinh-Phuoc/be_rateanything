using Modules.AppUsers.DTOs;
using Shared.Common;
using Shared.Provider;
using Shared.Responses;

namespace Modules.AppUsers.Interfaces;

public interface IAppUserService
{
    Task<BaseResponse> GetProfileAsync(AuthInfo authInfo, string? userId);
    Task<BaseResponse> GetUserProfileAsync(AuthInfo authInfo, string userId);
    Task<BaseResponse> FollowUserAsync(AuthInfo authInfo, string followingId);
    Task<BaseResponse> UnfollowUserAsync(AuthInfo authInfo, string followingId);
    Task<BaseResponse> GetFollowersAsync(AuthInfo authInfo, string userId, ClientQuery clientQuery);
    Task<BaseResponse> GetFollowingAsync(AuthInfo authInfo, string userId, ClientQuery clientQuery);
}