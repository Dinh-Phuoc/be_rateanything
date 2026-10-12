using OpenAI.Chat;

namespace Modules.AiChat.DTOs;

public sealed record AiMessageResponseDto(
    Guid Id,
    ChatMessageRole Role,
    string Content,
    DateTime CreatedAt,
    IReadOnlyList<AiToolCallResponseDto>? ToolCalls
);

public sealed record AiToolCallResponseDto(
    Guid Id,
    string ToolCallId,
    string FunctionName,
    string ArgumentsJson,
    string? ResultJson
);