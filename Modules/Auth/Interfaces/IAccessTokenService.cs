using Modules.AppUsers.Models;

namespace Modules.Auth.Services;

public interface IAccessTokenService
{
    string GenerateToken(AppUser user);
}