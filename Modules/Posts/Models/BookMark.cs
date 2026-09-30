using Modules.AppUsers.Models;

namespace Modules.Posts.Models;
public class Bookmark
{
    public Guid Id { get; set; }

    public Guid PostId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Post Post { get; set; } = null!;
}