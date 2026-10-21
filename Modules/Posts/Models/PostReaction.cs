using Modules.AppUsers.Models;
namespace Modules.Posts.Models;

public enum ReactionType
{
    Like,
    Dislike,
}

public class PostReaction
{
    public Guid Id { get; set; }

    public Guid PostId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public ReactionType Type { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
}