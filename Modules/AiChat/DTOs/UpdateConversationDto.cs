public sealed record UpdateConversationDto(
    string? Title,
    string? PreviousResponseId = null
);