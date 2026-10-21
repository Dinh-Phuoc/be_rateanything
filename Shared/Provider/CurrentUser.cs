using Modules.AppUsers.Models;

namespace Shared.Provider;

public class AuthInfo
{
    public AppUser CurrentUser { get; init; } = null!;
}
public interface ICurrentUserProvider
{
    AuthInfo AuthInfo { get; }
}

public class CurrentUserProvider : ICurrentUserProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public AuthInfo AuthInfo =>
        _httpContextAccessor.HttpContext?.Items["AuthInfo"] as AuthInfo
        ?? throw new UnauthorizedAccessException("Không tìm thấy thông tin xác thực");
}