using System.ComponentModel.DataAnnotations;
using Modules.Posts.Models;
namespace Modules.Posts.DTOs;
public class ReactToPostDto
{
    [Required(ErrorMessage = "ReactionType is required")]
    [EnumDataType(typeof(ReactionType), ErrorMessage = "ReactionType is not valid")]
    public required ReactionType ReactionType { get; set; }
}