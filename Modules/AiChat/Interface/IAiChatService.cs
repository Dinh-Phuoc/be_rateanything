using Modules.AiChat.DTOs;
using Modules.AiChat.Models;
using Modules.Llm.Interfaces;
using Shared.Common;
using Shared.Provider;
using Shared.Responses;

namespace Modules.AiChat.Interfaces;
public interface IAiChatService
{
    Task<BaseResponse<AiConversationResponseDto>> CreateConversationAsync(
        AuthInfo authInfo,
        CreateAiConversationDto dto,
        CancellationToken ct = default);

    Task<PagePaginatedResponse<AiConversationResponseDto>> GetConversationsAsync(
        ClientQuery clientQuery,
        AuthInfo authInfo,
        CancellationToken ct = default);

    Task<BaseResponse<AiConversationResponseDto>> GetConversationByIdAsync(
        Guid conversationId,
        AuthInfo authInfo,
        bool isGetMessages = false,
        CancellationToken ct = default);

    Task<CursorPaginatedResponse<AiMessageResponseDto>> GetMessagesAsync(
        ClientQuery query,
        AuthInfo authInfo,
        CancellationToken ct = default);

    Task<BaseResponse> UpdateConversationAsync(
        Guid conversationId,
        UpdateConversationDto dto,
        string userId,
        CancellationToken ct = default);

    Task<BaseResponse<Guid>> AddMessageAsync(
        AddMessageDto dto,
        string userId,
        CancellationToken ct = default);

    Task<BaseResponse> AddToolCallAsync(
        Guid messageId,
        string toolCallId,
        string functionName,
        string argumentsJson,
        string resultJson,
        CancellationToken ct = default);

    Task<int> GetMessageCountAsync(Guid conversationId, CancellationToken ct = default);

    Task<int> GetTodayConversationCountAsync(string userId, CancellationToken ct = default);
}