namespace Modules.AiChat.DTOs;
public sealed record AiConversationResponseDto(
    Guid Id,
    string Title,
    List<AiMessageResponseDto>? Messages,
    int? MessageCount = null
);