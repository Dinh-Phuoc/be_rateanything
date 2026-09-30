using System.ComponentModel.DataAnnotations;
using Modules.Posts.Models;

public class CreatePostDto
{
    [Required(ErrorMessage = "Content is required")]
    [MaxLength(3000, ErrorMessage = "Content must be less than 3000 characters")]
    public required string Content { get; set; }

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public required decimal Rating { get; set; }

    [MaxLength(3, ErrorMessage = "Maximum 3 images are allowed")]
    public ICollection<PostImageDto> Images { get; set; } = [];

    [MaxLength(10, ErrorMessage = "Maximum 10 links are allowed")]
    public ICollection<PostLinkDto> Links { get; set; } = [];
}

public class PostLinkDto
{
    [Required(ErrorMessage = "Url is required")]
    public required string Url { get; set; }

    [Required(ErrorMessage = "Type is required")]
    [EnumDataType(typeof(PostLinkType), ErrorMessage = "Invalid type")]
    public required PostLinkType Type { get; set; }
}

public class PostImageDto
{
    [Required(ErrorMessage = "Url is required")]
    public required string Url { get; set; }

    [Required(ErrorMessage = "PublicId is required")]
    public required string PublicId { get; set; }

    [Required(ErrorMessage = "Width is required")]
    public required double Width { get; set; }

    [Required(ErrorMessage = "Height is required")]
    public required double Height { get; set; }
}