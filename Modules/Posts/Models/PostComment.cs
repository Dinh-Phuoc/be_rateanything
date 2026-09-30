using Modules.AppUsers.Models;

namespace Modules.Posts.Models;
public class PostComment
{
    public Guid Id { get; set; }

    public Guid PostId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public Guid? ParentId { get; set; }

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public AppUser User { get; set; } = null!;

    public PostComment? Parent { get; set; }

    public ICollection<PostComment> Replies { get; set; } = [];
}