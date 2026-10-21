using System.ComponentModel.DataAnnotations;
using Modules.Posts.Models;

namespace Modules.Posts.DTOs;

public class CreatePostCommentDto
{
    [Required(ErrorMessage = "Nội dung không được để trống")]
    [MaxLength(1000, ErrorMessage = "Nội dung tối đa 1000 ký tự")]
    public required string Content { get; set; }

    public Guid? ParentCommentId { get; set; }

    [Range(1, 5, ErrorMessage = "Đánh giá phải từ 1 đến 5 sao")]
    public int? Rating { get; set; }
}

public class CommentResponseDto
{
    public required Guid Id { get; set; }
    public required string Content { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required AuthorDto Author { get; set; }
    public required Guid PostId { get; set; }
    public int? Rating { get; set; }
    public int ReplyCount { get; set; }  // chỉ comment gốc mới có giá trị > 0
    public int LikeCount { get; set; }
    public int DislikeCount { get; set; }
    public int? MyReaction { get; set; }  // 0=Like, 1=Dislike, null=No reaction
}

public class AuthorDto
{
    public required string Id { get; set; }
    public required string UserName { get; set; }
    public string? AvatarUrl { get; set; }
}

public class ReactToCommentDto
{
    /// <summary>
    /// Reaction type: 0=Like, 1=Dislike, null=xóa reaction hiện tại
    /// </summary>
    public CommentReactionType? ReactionType { get; set; }
}