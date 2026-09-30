using Modules.AppUsers.DTOs;
using Shared.Provider;
using Shared.Responses;

namespace Modules.AppUsers.Interfaces;

public interface IAppUserService
{

    Task<BaseResponse> GetProfileAsync(AuthInfo authInfo, string? userId);
}