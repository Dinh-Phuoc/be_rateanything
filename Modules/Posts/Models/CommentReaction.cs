using Modules.AppUsers.Models;

namespace Modules.Posts.Models;

public enum CommentReactionType
{
    Like,
    Dislike,
}

public class CommentReaction
{
    public Guid Id { get; set; }
    public Guid CommentId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public CommentReactionType Type { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
    public PostComment Comment { get; set; } = null!;
}
