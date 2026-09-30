namespace Modules.Posts.Models;

public class PostImage
{
    public required Guid Id { get; set; }

    public required Guid PostId { get; set; }

    public required string Url { get; set; }

    public required string PublicId { get; set; }

    public required double Width { get; set; }

    public required double Height { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? DeletedAt { get; set; }
}