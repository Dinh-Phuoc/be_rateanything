using Modules.Auth.Models;
using Modules.AppUsers.Models;
namespace Modules.Auth.Interfaces;

public interface IRefreshTokenService
{
    Task<RefreshToken> GenerateAsync(AppUser user);
    Task<RefreshToken?> GetActiveTokenAsync(string token);
    Task RevokeAsync(string token);
    Task RevokeAllForUserAsync(string userId);
}