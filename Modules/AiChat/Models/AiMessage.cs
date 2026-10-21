using OpenAI.Chat;

namespace Modules.AiChat.Models;
public class AiMessage
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public ChatMessageRole Role { get; set; }
    public required string Content { get; set; }
    public DateTime CreatedAt { get; set; }
    public AiConversation Conversation { get; set; } = null!;
    public ICollection<AiToolCall> ToolCalls { get; set; } = [];
}