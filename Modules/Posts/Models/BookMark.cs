namespace Modules.Posts.Models;

public class Bookmark
{
    public Guid Id { get; set; }

    public required Guid PostId { get; set; }

    public required string UserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Post Post { get; set; } = null!;
}