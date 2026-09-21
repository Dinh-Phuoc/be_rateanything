using Modules.Auth.DTOs;
using Shared.Responses;

namespace Modules.Auth.Interfaces;

public interface IAuthService
{
    Task<BaseResponse> RegisterAsync(RegisterDto dto);
}