namespace Modules.AiChat.Models;
public class AiConversation
{
    public Guid Id { get; set; }

    public required string UserId { get; set; }

    public string? PreviousResponseId { get; set; }

    public required string Title { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public ICollection<AiMessage> Messages { get; set; } = [];
}