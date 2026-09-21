using Microsoft.AspNetCore.Identity;

namespace Modules.AppUsers.Models;

public class AppUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public bool IsLockedOut => LockoutEnd > DateTimeOffset.UtcNow;
}