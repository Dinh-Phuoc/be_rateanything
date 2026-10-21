namespace Modules.AiChat.DTOs;
public sealed record CreateAiConversationDto(
    string Title,
    string? PreviousResponseId = null
);

public sealed record CreateAiMessageDto(
    string Content,
    string PreviousMessageId,
    Guid ConversationId
);