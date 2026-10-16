using Modules.AppUsers.Models;

namespace Modules.Posts.Models;
public class PostComment
{
    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int LikesCount { get; set; } = 0;
    public int DislikesCount { get; set; } = 0;
    public int? Rating { get; set; }
    public int RepliesCount { get; set; } = 0;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public AppUser User { get; set; } = null!;
    public PostComment? Parent { get; set; }
    public Post Post { get; set; } = null!;
    public ICollection<CommentReaction> Reactions { get; set; } = new List<CommentReaction>();
}