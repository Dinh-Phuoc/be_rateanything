using Modules.Posts.Models;

public class PostResponseDto
{
    public Guid Id { get; set; }
    public required string Content { get; set; }
    public decimal? Rating { get; set; }
    public int LikeCount { get; set; }
    public int DislikeCount { get; set; }
    public int CommentCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public required UserResponseDto Author { get; set; }
    public List<ImageResponseDto>? Images { get; set; }
    public List<LinkResponseDto>? Links { get; set; }
    public ReactionType? MyReaction { get; set; }
    public bool IsBookmarked { get; set; }
    public bool? IsViewed { get; set; }
}

public class UserResponseDto
{
    public required string Id { get; set; }
    public required string UserName { get; set; }
    public required string? AvatarUrl { get; set; }
}

public class ImageResponseDto
{
    public required string Url { get; set; }
    public required string PublicId { get; set; }
    public required double Width { get; set; }
    public required double Height { get; set; }
}

public class LinkResponseDto
{
    public required Guid Id { get; set; }
    public required string Url { get; set; }
    public required PostLinkType Type { get; set; }
}