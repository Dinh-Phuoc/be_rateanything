namespace Modules.AiChat.Models;
public class AiToolCall
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public required string ToolCallId { get; set; }

    public required string FunctionName { get; set; }

    public required string ArgumentsJson { get; set; }

    public string? ResultJson { get; set; }

    public DateTime CreatedAt { get; set; }

    public AiMessage Message { get; set; } = null!;
}