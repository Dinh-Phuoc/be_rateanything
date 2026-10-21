using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Modules.AiChat.DTOs;
using Modules.AiChat.Interfaces;
using Modules.AiChat.Models;
using OpenAI.Chat;
using Shared.Common;
using Shared.Data;
using Shared.Helpers;
using Shared.Helpers.CursorType;
using Shared.Provider;
using Shared.Responses;

namespace Modules.AiChat.Services;
public class AiChatService : IAiChatService
{
    private readonly AppDbContext _context;
    private readonly ILogger<AiChatService> _logger;
    public AiChatService(AppDbContext context, ILogger<AiChatService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<BaseResponse<AiConversationResponseDto>> CreateConversationAsync(
        AuthInfo authInfo,
        CreateAiConversationDto dto,
        CancellationToken ct = default)
    {

        try
        {
            var userId = authInfo.CurrentUser.Id;

            var now = DateTime.UtcNow;

            var conversation = new AiConversation
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                PreviousResponseId = dto.PreviousResponseId,
                Title = dto.Title,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.AiConversations.Add(conversation);

            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("Conversation created successfully");
            return ApiResponse.Success(new AiConversationResponseDto(conversation.Id, conversation.Title, null));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating conversation");
            return ApiResponse.Error<BaseResponse<AiConversationResponseDto>>(ex.Message);
        }
    }

    public async Task<BaseResponse<AiConversationResponseDto>> GetConversationByIdAsync(
        Guid conversationId,
        AuthInfo authInfo,
        bool isGetMessages = false,
        CancellationToken ct = default)
    {
        try
        {
            var userId = authInfo.CurrentUser.Id;

            // Get message count
            var messageCount = await _context.AiMessages
                .CountAsync(x =>
                    x.ConversationId == conversationId &&
                    (x.Role == ChatMessageRole.User || x.Role == ChatMessageRole.Assistant),
                    ct);

            var conversation = await _context.AiConversations
                                .AsNoTracking()
                                .Where(x => x.Id == conversationId)
                                .Select(x => new AiConversationResponseDto(
                                    x.Id,
                                    x.Title,
                                    isGetMessages ? x.Messages
                                        .OrderByDescending(m => m.CreatedAt)
                                        .Take(50)
                                        .OrderBy(m => m.CreatedAt)
                                        .Select(y => new AiMessageResponseDto(
                                            y.Id,
                                            y.Role,
                                            y.Content,
                                            y.CreatedAt,
                                            y.ToolCalls
                                                .Select(z => new AiToolCallResponseDto(
                                                    z.Id,
                                                    z.ToolCallId,
                                                    z.FunctionName,
                                                    z.ArgumentsJson,
                                                    z.ResultJson
                                                ))
                                                .ToList()
                                        ))
                                        .ToList()
                                        : null,
                                    messageCount
                                ))
                                .FirstOrDefaultAsync(ct);

            if (conversation is null)
            {
                _logger.LogWarning("Conversation not found for user {UserId} and conversation {ConversationId}",
                userId, conversationId);
                return ApiResponse.NotFound
                <BaseResponse<AiConversationResponseDto>>("Cuộc hội thoại không tồn tại.");
            }

            return ApiResponse.Success(conversation);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Error getting conversation by ID");
            return ApiResponse.Error
            <BaseResponse<AiConversationResponseDto>>("Có lỗi xảy ra khi tải cuộc hội thoại, vui lòng thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting conversation by ID");
            return ApiResponse.Error
            <BaseResponse<AiConversationResponseDto>>("Có lỗi xảy ra khi tải cuộc hội thoại, vui lòng thử lại.");
        }
    }

    public async Task<PagePaginatedResponse<AiConversationResponseDto>> GetConversationsAsync(
    ClientQuery clientQuery,
    AuthInfo authInfo,
    CancellationToken ct = default)
    {
        try
        {
            var userId = authInfo.CurrentUser.Id;

            var query = _context.AiConversations
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    x.DeletedAt == null);

            // Sort
            query = query.OrderByDescending(x => x.UpdatedAt);

            // Total
            var totalItems = await query.CountAsync(ct);

            // Pagination
            var pageSize = Math.Clamp(
                clientQuery.PageSize,
                1,
                100
            );

            var currentPage = Math.Max(
                clientQuery.CurrentPage,
                1
            );

            var conversations = await query
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    Conversation = x,
                    MessageCount = x.Messages.Count(m =>
                        m.Role == ChatMessageRole.User || m.Role == ChatMessageRole.Assistant)
                })
                .ToListAsync(ct);

            var conversationDtos = conversations
                .Select(c => new AiConversationResponseDto(
                    c.Conversation.Id,
                    c.Conversation.Title,
                    null,
                    c.MessageCount
                ))
                .ToList();

            return ApiResponse.PagePaginated(
                conversationDtos,
                currentPage,
                pageSize,
                totalItems
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting conversations for user {UserId}",
                authInfo.CurrentUser.Id
            );

            return ApiResponse.Error<PagePaginatedResponse<AiConversationResponseDto>>(ex.Message);
        }
    }

    public async Task<CursorPaginatedResponse<AiMessageResponseDto>> GetMessagesAsync(
        ClientQuery clientQuery,
        AuthInfo authInfo,
        CancellationToken ct = default)
    {
        try
        {

            var userId = authInfo.CurrentUser.Id;
            var conversationId = ClientQueryParser.ParseQuery(clientQuery.Query).GetValueOrDefault("conversationId");

            if (conversationId is null)
            {
                _logger.LogWarning("Conversation ID is required");
                return ApiResponse.Error<CursorPaginatedResponse<AiMessageResponseDto>>("Conversation ID is required");
            }

            var conversationExists = await _context.AiConversations
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == new Guid(conversationId) &&
                    x.UserId == userId &&
                    x.DeletedAt == null,
                    ct);

            if (!conversationExists)
            {
                _logger.LogWarning(
                    "Conversation not found for user {UserId} and conversation {ConversationId}",
                    userId, conversationId
                );

                return ApiResponse.NotFound<CursorPaginatedResponse<AiMessageResponseDto>>("Cuộc hội thoại không tồn tại.");
            }

            var pageSize = Math.Clamp(
                clientQuery.PageSize,
                1,
                100
            );

            var query = _context.AiMessages
                .AsNoTracking()
                .Where(x => x.ConversationId == new Guid(conversationId)
                && (x.Role == ChatMessageRole.User || x.Role == ChatMessageRole.Assistant));


            if (!string.IsNullOrWhiteSpace(clientQuery.Cursor))
            {
                var cursor = CursorHelper.Decode<AiChatMessageCursor>(clientQuery.Cursor);

                if (cursor is null)
                {
                    _logger.LogWarning("Invalid cursor {Cursor}", clientQuery.Cursor);
                    return ApiResponse.Error<CursorPaginatedResponse<AiMessageResponseDto>>("Có lỗi xảy ra khi tải lịch sử chat, vui lòng thử lại.");
                }

                query = query.Where(x =>
                        x.CreatedAt < cursor.CreatedAt ||
                        (
                            x.CreatedAt == cursor.CreatedAt &&
                            x.Id.CompareTo(cursor.Id) < 0
                        )
                );
            }


            var messagesQuery = query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Select(x => new AiMessageResponseDto(
                    x.Id,
                    x.Role,
                    x.Content,
                    x.CreatedAt,
                    x.ToolCalls
                        .OrderBy(t => t.CreatedAt)
                        .Select(t => new AiToolCallResponseDto(
                            t.Id,
                            t.ToolCallId,
                            t.FunctionName,
                            t.ArgumentsJson,
                            t.ResultJson
                        ))
                        .ToList()
                ));

            var result = await CursorHelper.BuildCursorPaginateAsync(
                messagesQuery,
                pageSize,
                x => new AiChatMessageCursor(x.CreatedAt, x.Id)
            );

            var total = await messagesQuery.CountAsync(ct);

            return ApiResponse.CursorPaginated(
                result.Items,
                result.NextCursor,
                result.HasNextPage,
                total
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error getting history messages with query {Query}",
                clientQuery.Query
            );

            return ApiResponse.Error<CursorPaginatedResponse<AiMessageResponseDto>>("Có lỗi xảy ra khi tải lịch sử chat, vui lòng thử lại.");
        }
    }

    public async Task<BaseResponse<Guid>> AddMessageAsync(
        AddMessageDto dto,
        string userId,
        CancellationToken ct = default)
    {
        try
        {
            var conversation = await _context.AiConversations
                .FirstOrDefaultAsync(x =>
                    x.Id == dto.ConversationId &&
                    x.UserId == userId &&
                    x.DeletedAt == null,
                    ct);

            if (conversation is null)
            {
                _logger.LogWarning("Conversation not found for user {UserId} and conversation {ConversationId}", userId, dto.ConversationId);
                return ApiResponse.NotFound<BaseResponse<Guid>>("Cuộc hội thoại không tồn tại.");
            }

            var message = new AiMessage
            {
                Id = Guid.NewGuid(),
                ConversationId = dto.ConversationId,
                Role = dto.Role,
                Content = dto.Content,
                CreatedAt = DateTime.UtcNow
            };

            _context.AiMessages.Add(message);

            await _context.SaveChangesAsync(ct);

            return ApiResponse.Success(message.Id);
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Occurred database error when adding message");
            return ApiResponse.Error<BaseResponse<Guid>>("Có lỗi xảy ra khi thêm tin nhắn, vui lòng thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding message");
            return ApiResponse.Error<BaseResponse<Guid>>("Có lỗi xảy ra khi thêm tin nhắn, vui lòng thử lại.");
        }
    }

    public async Task<BaseResponse> AddToolCallAsync(
        Guid messageId,
        string toolCallId,
        string functionName,
        string argumentsJson,
        string resultJson,
        CancellationToken ct = default)
    {
        try
        {
            var message = await _context.AiMessages
                .FirstOrDefaultAsync(x =>
                    x.Id == messageId,
                    ct);

            if (message is null)
            {
                _logger.LogWarning("Message not found for messageId {MessageId}", messageId);
                return ApiResponse.NotFound<BaseResponse>("Tin nhắn không tồn tại.");
            }

            var toolCall = new AiToolCall
            {
                Id = Guid.NewGuid(),
                MessageId = messageId,
                ToolCallId = toolCallId,
                FunctionName = functionName,
                ArgumentsJson = argumentsJson,
                ResultJson = resultJson,
                CreatedAt = DateTime.UtcNow
            };

            _context.AiToolCalls.Add(toolCall);

            await _context.SaveChangesAsync(ct);

            _logger.LogInformation("Tool call saved successfully for message {MessageId}, tool: {FunctionName}", messageId, functionName);

            return ApiResponse.Success();
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "Occurred database error when adding tool call");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra khi lưu tool call, vui lòng thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding tool call");
            return ApiResponse.Error<BaseResponse>("Có lỗi xảy ra khi lưu tool call, vui lòng thử lại.");
        }
    }

    public async Task<BaseResponse> UpdateConversationAsync(
        Guid conversationId,
        UpdateConversationDto dto,
        string userId,
        CancellationToken ct = default)
    {
        try
        {
            var affectedRows = await _context.AiConversations
                .Where(x =>
                    x.Id == conversationId &&
                    x.UserId == userId &&
                    x.DeletedAt == null)
                .ExecuteUpdateAsync(setters =>
                    setters
                        .SetProperty(
                            x => x.Title,
                            dto.Title)
                        .SetProperty(
                            x => x.PreviousResponseId,
                            dto.PreviousResponseId)
                        .SetProperty(
                            x => x.UpdatedAt,
                            DateTime.UtcNow),
                    ct);

            if (affectedRows == 0)
            {
                return ApiResponse.NotFound<BaseResponse>(
                    "Cuộc hội thoại không tồn tại.");
            }

            return ApiResponse.Success();
        }
        catch (DbException ex)
        {
            _logger.LogError(
                ex,
                "Occurred database error when updating conversation");

            return ApiResponse.Error<BaseResponse>(
                "Có lỗi xảy ra khi cập nhật cuộc hội thoại, vui lòng thử lại.");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error updating conversation");

            return ApiResponse.Error<BaseResponse>(
                "Có lỗi xảy ra khi cập nhật cuộc hội thoại, vui lòng thử lại.");
        }
    }

    public async Task<int> GetMessageCountAsync(Guid conversationId, CancellationToken ct = default)
    {
        return await _context.AiMessages
            .AsNoTracking()
            .CountAsync(x =>
                x.ConversationId == conversationId &&
                (x.Role == ChatMessageRole.User || x.Role == ChatMessageRole.Assistant),
                ct);
    }

    public async Task<int> GetTodayConversationCountAsync(string userId, CancellationToken ct = default)
    {
        var todayStart = DateTime.UtcNow.Date;
        var todayEnd = todayStart.AddDays(1);

        return await _context.AiConversations
            .AsNoTracking()
            .CountAsync(x =>
                x.UserId == userId &&
                x.CreatedAt >= todayStart &&
                x.CreatedAt < todayEnd,
                ct);
    }
}