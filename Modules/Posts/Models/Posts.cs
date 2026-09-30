using Modules.AppUsers.Models;

namespace Modules.Posts.Models;

public class Post
{
    public required Guid Id { get; set; }
    public required string AuthorId { get; set; } = string.Empty;
    public required string Content { get; set; } = string.Empty;
    public required decimal Rating { get; set; }
    public int LikeCount { get; set; }
    public int DislikeCount { get; set; }
    public int CommentCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<PostReaction> Reactions { get; set; } = [];
    public ICollection<Bookmark> Bookmarks { get; set; } = [];
    public AppUser Author { get; set; } = null!;
    public ICollection<PostImage> Images { get; set; } = [];
    public ICollection<PostLink> Links { get; set; } = [];
    public ICollection<PostComment> Comments { get; set; } = [];
}