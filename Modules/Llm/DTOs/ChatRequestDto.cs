namespace Modules.Llm.DTOs;
public sealed record ChatRequestDto(
    string? PreviousResponseId,
    Guid? ConversationId,
    string Message
);