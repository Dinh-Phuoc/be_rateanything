using OpenAI.Chat;

public record AddMessageDto(
    Guid ConversationId,
    ChatMessageRole Role,
    string Content
);