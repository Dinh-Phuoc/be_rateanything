// #pragma warning disable OPENAI001

// using OpenAI.Responses;
// using Modules.Llm.Interfaces;
// using System.Runtime.CompilerServices;
// using System.ClientModel;
// using System.Text.Json;
// using Shared.Responses;
// using Modules.AiChat.Interfaces;
// using Modules.Llm.DTOs;
// using Shared.Provider;
// using Modules.AiChat.Models;
// using System.Text;
// using OpenAI.Chat;
// using Modules.AiChat.DTOs;
// using Modules.Llm.BackgroundJobs;
// using Shared.Common;
// using OpenAI;

// namespace Modules.Llm.Services;

// public class LlmService : ILlmService
// {
//     private readonly ResponsesClient _responsesClient;
//     private readonly ChatClient _chatClient;
//     private readonly string _model;
//     private readonly ILogger<LlmService> _logger;
//     private readonly IAiChatService _aiChatService;
//     private readonly IAssistantTurnQueue _assistantTurnQueue;
//     private readonly IReadOnlyDictionary<string, IAiTool> _toolsByName;
//     private readonly IReadOnlyList<ResponseTool> _toolDefinitions;

//     private const int MaxToolCallDepth = 5; // chặn vòng lặp vô hạn nếu AI cứ gọi tool liên tục

//     public LlmService(
//         IConfiguration configuration,
//         ILogger<LlmService> logger,
//         IAiChatService aiChatService,
//         IAssistantTurnQueue assistantTurnQueue,
//         IEnumerable<IAiTool> tools)
//     {
//         _logger = logger;
//         _aiChatService = aiChatService;
//         _assistantTurnQueue = assistantTurnQueue;
//         _model = configuration["Ai:Model"] ?? "gw2/gemini-3.5-flash";

//         var toolList = tools.ToList();
//         _toolsByName = toolList.ToDictionary(t => t.Definition.FunctionName);
//         _toolDefinitions = toolList
//                         .Select(t => ResponseTool.CreateFunctionTool(
//                             functionName: t.Definition.FunctionName,
//                             functionDescription: t.Definition.FunctionDescription,
//                             functionParameters: t.Definition.FunctionParameters,
//                             strictModeEnabled: t.Definition.StrictModeEnabled))
//                         .ToList();

//         var options = new ResponsesClientOptions { Endpoint = new Uri(configuration["Ai:Url"]!) };
//         _responsesClient = new ResponsesClient(new ApiKeyCredential(configuration["Ai:ApiKey"]!), options);

//         var endpoint = new Uri(configuration["Ai:Url"]!);
//         var apiKey = configuration["Ai:ApiKey"]!;

//         var clientOptions = new OpenAIClientOptions
//         {
//             Endpoint = endpoint
//         };

//         var openAIClient = new OpenAIClient(
//             new ApiKeyCredential(apiKey),
//             clientOptions);

//         _chatClient = openAIClient.GetChatClient(_model);
//     }

//     private const string SystemPrompt = """
//         Bạn là trợ lý viết bài đánh giá cho RateAnything.
//         1. Trò chuyện để hiểu trải nghiệm của user, gợi ý nội dung và số sao phù hợp. KHÔNG gọi tool create_post ở bước này.
//         2. Khi đã có đủ nội dung, tóm tắt lại và HỎI XÁC NHẬN rõ ràng trước khi đăng.
//         3. CHỈ gọi tool create_post khi user xác nhận rõ ràng (ví dụ: "đồng ý", "đăng đi", "ok").
//         4. Dùng ĐÚNG nội dung đã chốt trong hội thoại khi gọi tool.
//         5. Sau khi tool trả kết quả, thông báo cho user kèm link bài viết.
//         """;

//     public async IAsyncEnumerable<LlmStreamEvent> RespondStreamAsync(
//         ChatRequestDto request,
//         AuthInfo authInfo,
//         [EnumeratorCancellation] CancellationToken ct = default)
//     {
//         BaseResponse<AiConversationResponseDto> conversation = request.ConversationId is null
//             ? await _aiChatService.CreateConversationAsync(authInfo, new CreateAiConversationDto("New Conversation", null), ct)
//             : await _aiChatService.GetConversationByIdAsync(request.ConversationId.Value, authInfo, true, ct);

//         if (!conversation.Success)
//         {
//             yield return new LlmStreamError(conversation.Message!);
//             yield break;
//         }

//         var conversationData = conversation.Data!;

//         var messages = new List<LlmMessage>();
//         if (request.ConversationId is null)
//         {
//             messages.Add(new(ChatMessageRole.System, SystemPrompt));
//         }
//         else
//         {
//             messages = conversationData.Messages.Select(m => new LlmMessage(m.Role, m.Content)).ToList();
//         }

//         messages.Add(new(ChatMessageRole.User, request.Message));

//         var addUserMessageResponse = await _aiChatService.AddMessageAsync(
//             new AddMessageDto(conversationData.Id, ChatMessageRole.User, request.Message),
//             authInfo.CurrentUser.Id, ct);

//         _logger.LogWarning(
//             "User message added: {Message}",
//             addUserMessageResponse.Message);

//         if (!addUserMessageResponse.Success)
//         {
//             _logger.LogError("Error adding user message: {Message}", addUserMessageResponse.Message);
//             yield return new LlmStreamError(addUserMessageResponse.Message!);
//             yield break;
//         }

//         var createOptions = BuildOptions(messages, streaming: true);
//         _logger.LogWarning(
//             "Create options: {Options}",
//             JsonSerializer.Serialize(createOptions));
//         var responseContent = new StringBuilder();
//         var pendingToolCalls = new List<LlmToolCall>();
//         string? responseId = null;
//         var sawText = false;
//         var sawToolCall = false;
//         var updateCount = 0;

//         await foreach (var update in _responsesClient.CreateResponseStreamingAsync(createOptions, ct))
//         {
//             updateCount++;

//             _logger.LogWarning(
//                 "AI stream update #{Count}: {Type}",
//                 updateCount,
//                 update.GetType().Name);

//             switch (update)
//             {
//                 case StreamingResponseCompletedUpdate completed:
//                     {
//                         _logger.LogWarning(
//                             "=========== RESPONSE COMPLETED ===========");

//                         _logger.LogWarning(
//                             "Type: {Type}",
//                             completed.GetType().FullName);

//                         _logger.LogWarning(
//                             "JSON: {Json}",
//                             JsonSerializer.Serialize(completed));

//                         _logger.LogWarning(
//                             "==========================================");

//                         break;
//                     }
//                 case StreamingResponseOutputTextDeltaUpdate delta:
//                     sawText = true;

//                     responseContent.Append(delta.Delta);

//                     yield return new LlmTextDelta(delta.Delta);
//                     break;

//                 case StreamingResponseOutputItemDoneUpdate outputItemDone:
//                     {
//                         if (outputItemDone.Item is FunctionCallResponseItem functionCall)
//                         {
//                             sawToolCall = true;

//                             _logger.LogWarning(
//                                 "AI tool call: ItemId={ItemId}, CallId={CallId}, Function={Function}",
//                                 functionCall.Id,
//                                 functionCall.CallId,
//                                 functionCall.FunctionName);

//                             pendingToolCalls.Add(new LlmToolCall
//                             {
//                                 CallId = functionCall.CallId,
//                                 FunctionName = functionCall.FunctionName,
//                                 FunctionArguments = functionCall.FunctionArguments,
//                             });
//                         }

//                         break;
//                     }

//                 case StreamingResponseCreatedUpdate created:
//                     responseId = created.Response.Id;

//                     _logger.LogWarning(
//                         "AI response created: {ResponseId}",
//                         responseId);

//                     break;
//             }
//         }

//         _logger.LogInformation(
//     "AI response finished. ResponseId={ResponseId}, Updates={Updates}, SawText={SawText}, SawToolCall={SawToolCall}, TextLength={TextLength}, ToolCalls={ToolCalls}",
//     responseId,
//     updateCount,
//     sawText,
//     sawToolCall,
//     responseContent.Length,
//     pendingToolCalls.Count);

//         // ===== Vòng lặp thực thi tool =====
//         var depth = 0;
//         while (pendingToolCalls.Count > 0 && depth < MaxToolCallDepth)
//         {
//             depth++;
//             if (pendingToolCalls.Count > 0)
//             {
//                 yield return new LlmToolCallReady(pendingToolCalls);
//             }

//             var outputItems = new List<ResponseItem>();

//             foreach (var call in pendingToolCalls)
//             {
//                 string resultJson;

//                 if (_toolsByName.TryGetValue(call.FunctionName, out var tool))
//                 {
//                     try
//                     {
//                         resultJson = await tool.ExecuteAsync(call.FunctionArguments, authInfo, ct);
//                     }
//                     catch (Exception ex)
//                     {
//                         _logger.LogError(ex, "Tool {Tool} execution failed", call.FunctionName);
//                         resultJson = JsonSerializer.Serialize(new { status = "error", message = "Thực thi công cụ thất bại" });
//                     }
//                 }
//                 else
//                 {
//                     _logger.LogWarning("Unknown tool requested by AI: {Tool}", call.FunctionName);
//                     resultJson = JsonSerializer.Serialize(new { status = "error", message = "Công cụ không tồn tại" });
//                 }

//                 outputItems.Add(ResponseItem.CreateFunctionCallOutputItem(call.CallId, resultJson));
//             }

//             // Gửi kết quả tool ngược lại, tiếp tục đúng response cũ qua PreviousResponseId
//             // KHÔNG cần gửi lại system/user message — model đã giữ ngữ cảnh
//             var continueOptions = new CreateResponseOptions
//             {
//                 Model = _model,
//                 StreamingEnabled = true,
//             };

//             foreach (var item in outputItems) continueOptions.InputItems.Add(item);
//             foreach (var def in _toolDefinitions) continueOptions.Tools.Add(def);

//             pendingToolCalls = [];
//             string? nextResponseId = null;

//             await foreach (var update in _responsesClient.CreateResponseStreamingAsync(continueOptions, ct))
//             {
//                 switch (update)
//                 {
//                     case StreamingResponseOutputTextDeltaUpdate delta:
//                         responseContent.Append(delta.Delta);
//                         yield return new LlmTextDelta(delta.Delta);
//                         break;
//                     case StreamingResponseOutputItemDoneUpdate outputItemDone:
//                         {
//                             if (outputItemDone.Item is FunctionCallResponseItem functionCall)
//                             {
//                                 pendingToolCalls.Add(new LlmToolCall
//                                 {
//                                     CallId = functionCall.CallId,
//                                     FunctionName = functionCall.FunctionName,
//                                     FunctionArguments = functionCall.FunctionArguments,
//                                 });
//                             }

//                             break;
//                         }
//                     case StreamingResponseCreatedUpdate created:
//                         nextResponseId = created.Response.Id;
//                         break;
//                 }
//             }

//             responseId = nextResponseId ?? responseId;
//         }

//         if (responseId is null)
//         {
//             _logger.LogWarning("No responseId received for conversation {ConversationId}", conversationData.Id);
//         }

//         await _assistantTurnQueue.EnqueueAsync(new PersistAssistantTurnJob(
//             conversationData.Id, authInfo.CurrentUser.Id, responseContent.ToString(), responseId), ct);

//         yield return new LlmDone(responseId ?? string.Empty);
//     }

//     private CreateResponseOptions BuildOptions(IReadOnlyList<LlmMessage> messages, bool streaming)
//     {
//         var options = new CreateResponseOptions
//         {
//             Model = _model,
//             StreamingEnabled = streaming
//         };

//         foreach (var item in messages.Select(MapToResponseItem))
//         {
//             options.InputItems.Add(item);
//         }

//         foreach (var def in _toolDefinitions)
//         {
//             options.Tools.Add(def);
//         }

//         return options;
//     }

//     private static ResponseItem MapToResponseItem(LlmMessage msg) => msg.Role switch
//     {
//         ChatMessageRole.System => ResponseItem.CreateSystemMessageItem(msg.Content),
//         ChatMessageRole.User => ResponseItem.CreateUserMessageItem(msg.Content),
//         ChatMessageRole.Assistant => ResponseItem.CreateAssistantMessageItem(msg.Content),
//         ChatMessageRole.Tool => ResponseItem.CreateFunctionCallOutputItem(msg.ToolCallId!, msg.Content),
//         _ => throw new ArgumentException($"Unknown role: {msg.Role}"),
//     };
// }
using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Modules.AiChat.DTOs;
using Modules.AiChat.Interfaces;
using Modules.Llm.BackgroundJobs;
using Modules.Llm.DTOs;
using Modules.Llm.Interfaces;
using OpenAI;
using OpenAI.Chat;
using Shared.Provider;

namespace Modules.Llm.Services;

public class LlmService : ILlmService
{
    private readonly ChatClient _chatClient;
    private readonly string _model;
    private const int MaxMessagesPerConversation = 50;
    private const int MaxDailyConversations = 5;

    private readonly ILogger<LlmService> _logger;
    private readonly IAiChatService _aiChatService;
    private readonly IAssistantTurnQueue _assistantTurnQueue;
    private readonly IMemoryCache _cache;

    private readonly IReadOnlyDictionary<string, IAiTool> _toolsByName;
    private readonly IReadOnlyList<ChatTool> _toolDefinitions;

    private const int MaxToolCallDepth = 5;
    private const int MaxDailyAiCalls = 20;

    private readonly string _systemPrompt;

    public LlmService(
        IConfiguration configuration,
        ILogger<LlmService> logger,
        IAiChatService aiChatService,
        IAssistantTurnQueue assistantTurnQueue,
        IEnumerable<IAiTool> tools,
        IWebHostEnvironment environment,
        IMemoryCache cache)
    {
        _logger = logger;
        _aiChatService = aiChatService;
        _assistantTurnQueue = assistantTurnQueue;
        _cache = cache;

        _model = configuration["Ai:Model"]
            ?? "gw2/gemini-3.5-flash";

        var toolList = tools.ToList();

        _toolsByName = toolList.ToDictionary(
            x => x.Definition.FunctionName);

        _toolDefinitions = toolList
            .Select(CreateChatTool)
            .ToList();

        var apiKey = configuration["Ai:ApiKey"]
            ?? throw new InvalidOperationException(
                "Ai:ApiKey is not configured.");

        var endpoint = configuration["Ai:Url"]
            ?? throw new InvalidOperationException(
                "Ai:Url is not configured.");

        var clientOptions = new OpenAIClientOptions
        {
            Endpoint = new Uri(endpoint)
        };

        var openAiClient = new OpenAIClient(
            new ApiKeyCredential(apiKey),
            clientOptions);

        _chatClient = openAiClient.GetChatClient(_model);

        var promptPath = Path.Combine(
       environment.ContentRootPath,
       "Modules",
       "Llm",
       "Prompts",
       "general-prompt.md");

        if (!File.Exists(promptPath))
        {
            throw new FileNotFoundException(
                "AI system prompt file not found.",
                promptPath);
        }

        _systemPrompt = File.ReadAllText(promptPath);
    }

    private static ChatTool CreateChatTool(IAiTool tool)
    {
        return ChatTool.CreateFunctionTool(
            functionName: tool.Definition.FunctionName,
            functionDescription: tool.Definition.FunctionDescription,
            functionParameters: tool.Definition.FunctionParameters,
            functionSchemaIsStrict: tool.Definition.StrictModeEnabled);
    }

    public async IAsyncEnumerable<LlmStreamEvent> RespondStreamAsync(
        ChatRequestDto request,
        AuthInfo authInfo,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Check conversation limit per day (5 new conversations max)
        if (request.ConversationId is null)
        {
            var todayConversationCount = await _aiChatService.GetTodayConversationCountAsync(authInfo.CurrentUser.Id, ct);
            if (todayConversationCount >= MaxDailyConversations)
            {
                _logger.LogWarning("Conversation limit exceeded for user {UserId}", authInfo.CurrentUser.Id);
                yield return new LlmStreamError("Bạn đã tạo đủ 5 cuộc trò chuyện hôm nay. Vui lòng tiếp tục cuộc trò chuyện hiện có hoặc thử lại vào ngày mai.");
                yield break;
            }
        }

        var conversation =
             request.ConversationId is null
                 ? await _aiChatService.CreateConversationAsync(
                     authInfo,
                     new CreateAiConversationDto(
                         "New Conversation",
                         null),
                     ct)
                 : await _aiChatService.GetConversationByIdAsync(
                     request.ConversationId.Value,
                     authInfo,
                     true,
                     ct);

        if (!conversation.Success)
        {
            _logger.LogError(
                "Error getting conversation: {Message}",
                conversation.Message);

            yield return new LlmStreamError(
                conversation.Message!);

            yield break;
        }

        var conversationData = conversation.Data!;

        // Rate limit check - 20 calls per day per user
        if (!CheckRateLimit(authInfo.CurrentUser.Id))
        {
            _logger.LogWarning("Rate limit exceeded for user {UserId}", authInfo.CurrentUser.Id);
            yield return new LlmStreamError("Bạn đã sử dụng hết 20 lần gọi AI hôm nay. Vui lòng thử lại vào ngày mai.");
            yield break;
        }

        // Check message limit per conversation (50 messages max)
        if (request.ConversationId is not null)
        {
            var messageCount = await _aiChatService.GetMessageCountAsync(conversationData.Id, ct);
            if (messageCount >= MaxMessagesPerConversation)
            {
                _logger.LogWarning("Message limit exceeded for conversation {ConversationId}", conversationData.Id);
                yield return new LlmStreamError("Cuộc trò chuyện đã đạt giới hạn 50 tin nhắn. Vui lòng tạo cuộc trò chuyện mới.");
                yield break;
            }
        }

        // Track if this is a new conversation (for title update later)
        var isNewConversation = request.ConversationId is null;

        // Build ChatClient messages
        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(_systemPrompt)
        };

        if (request.ConversationId is not null)
        {
            foreach (var message in conversationData.Messages!)
            {
                switch (message.Role)
                {
                    case ChatMessageRole.User:

                        if (!string.IsNullOrWhiteSpace(message.Content))
                        {
                            messages.Add(
                                new UserChatMessage(message.Content));
                        }

                        break;

                    case ChatMessageRole.Assistant:

                        if (!string.IsNullOrWhiteSpace(message.Content))
                        {
                            messages.Add(
                                new AssistantChatMessage(message.Content));
                        }

                        break;
                }
            }
        }

        messages.Add(
            new UserChatMessage(request.Message));

        // Save user message and get messageId
        var addUserMessageResponse =
            await _aiChatService.AddMessageAsync(
                new AddMessageDto(
                    conversationData.Id,
                    ChatMessageRole.User,
                    request.Message),
                authInfo.CurrentUser.Id,
                ct);

        if (!addUserMessageResponse.Success)
        {
            _logger.LogError(
                "Error adding user message: {Message}",
                addUserMessageResponse.Message);

            yield return new LlmStreamError(
                addUserMessageResponse.Message!);

            yield break;
        }

        var userMessageId = addUserMessageResponse.Data;

        // ChatClient options
        var options = new ChatCompletionOptions();

        foreach (var tool in _toolDefinitions)
        {
            options.Tools.Add(tool);
        }

        // Tool loop
        var depth = 0;

        while (depth < MaxToolCallDepth)
        {
            ct.ThrowIfCancellationRequested();

            depth++;

            var assistantText = new StringBuilder();

            var toolCallIds = new Dictionary<int, string>();
            var toolCallNames = new Dictionary<int, string>();
            var toolCallArguments = new Dictionary<int, StringBuilder>();

            ChatFinishReason? finishReason = null;

            // Stream ChatClient
            await foreach (StreamingChatCompletionUpdate update in _chatClient.CompleteChatStreamingAsync(messages, options, ct))
            {
                // Text
                foreach (var contentPart in update.ContentUpdate)
                {
                    if (string.IsNullOrEmpty(contentPart.Text))
                        continue;

                    assistantText.Append(
                        contentPart.Text);

                    _logger.LogInformation(
                        "SSE Stream: yield LlmTextDelta with {Length} chars: {Text}",
                        contentPart.Text.Length,
                        contentPart.Text.Length > 50 ? contentPart.Text[..50] + "..." : contentPart.Text);

                    yield return new LlmTextDelta(
                        contentPart.Text);
                }

                // Tool calls
                foreach (var toolCallUpdate in update.ToolCallUpdates)
                {
                    if (toolCallUpdate.ToolCallId is not null)
                    {
                        toolCallIds[toolCallUpdate.Index] =
                            toolCallUpdate.ToolCallId;
                    }

                    if (toolCallUpdate.FunctionName is not null)
                    {
                        toolCallNames[toolCallUpdate.Index] =
                            toolCallUpdate.FunctionName;
                    }

                    if (toolCallUpdate.FunctionArgumentsUpdate is not null)
                    {
                        if (!toolCallArguments.TryGetValue(
                                toolCallUpdate.Index,
                                out var builder))
                        {
                            builder = new StringBuilder();

                            toolCallArguments[toolCallUpdate.Index] =
                                builder;
                        }

                        builder.Append(
                            toolCallUpdate.FunctionArgumentsUpdate
                                .ToString());
                    }
                }

                // Finish reason
                if (update.FinishReason is not null)
                {
                    finishReason = update.FinishReason;
                }
            }

            // 6. Model finished normally
            if (finishReason == ChatFinishReason.Stop)
            {
                var finalText =
                    assistantText.ToString();

                if (string.IsNullOrWhiteSpace(finalText))
                {
                    _logger.LogError(
                        "ChatClient returned Stop but empty text.");

                    yield return new LlmStreamError(
                        "AI không trả về nội dung.");

                    yield break;
                }

                await _assistantTurnQueue.EnqueueAsync(
                    new PersistAssistantTurnJob(
                        conversationData.Id,
                        authInfo.CurrentUser.Id,
                        finalText,
                        null),
                    ct);

                // Update conversation title from first AI response (for new conversations)
                if (isNewConversation)
                {
                    var newTitle = finalText.Length > 100
                        ? finalText[..100] + "..."
                        : finalText;

                    var updateConversationResponse = await _aiChatService.UpdateConversationAsync(
                        conversationData.Id,
                        new UpdateConversationDto(Title: newTitle),
                        authInfo.CurrentUser.Id,
                        ct);

                    if (!updateConversationResponse.Success)
                    {
                        _logger.LogError(
                            "Error updating conversation title: {Message}",
                            updateConversationResponse.Message);
                    }
                }

                yield return new LlmDone(
                    string.Empty);

                yield break;
            }

            // Model requested tools
            if (finishReason == ChatFinishReason.ToolCalls)
            {
                var toolCalls = new List<ChatToolCall>();

                foreach (var index in toolCallIds.Keys)
                {
                    var callId = toolCallIds[index];
                    var functionName = toolCallNames[index];

                    var arguments =
                        toolCallArguments.TryGetValue(index, out var builder)
                            ? builder.ToString()
                            : "{}";

                    toolCalls.Add(
                        ChatToolCall.CreateFunctionToolCall(
                            callId,
                            functionName,
                            BinaryData.FromString(arguments)));
                }

                // Add assistant message containing tool calls
                var assistantMessage =
                    new AssistantChatMessage(toolCalls);

                if (assistantText.Length > 0)
                {
                    assistantMessage.Content.Add(
                        ChatMessageContentPart.CreateTextPart(
                            assistantText.ToString()));
                }

                messages.Add(assistantMessage);

                // Build assistant content string for saving to DB
                // Nếu có tool calls → dùng role Tool để FE không hiển thị
                var assistantContent = assistantText.ToString();
                var messageRole = ChatMessageRole.Assistant;

                if (toolCalls.Count > 0)
                {
                    var toolCallsJson = JsonSerializer.Serialize(
                        toolCalls.Select(tc => new
                        {
                            id = tc.Id,
                            function = new
                            {
                                name = tc.FunctionName,
                                arguments = tc.FunctionArguments.ToString()
                            }
                        }));

                    if (!string.IsNullOrEmpty(assistantContent))
                    {
                        assistantContent += "\n" + toolCallsJson;
                    }
                    else
                    {
                        assistantContent = toolCallsJson;
                    }

                    // Đánh dấu là Tool message để FE không hiển thị
                    messageRole = ChatMessageRole.Tool;
                }

                // Save assistant message to DB and get messageId
                // Dùng role Tool nếu có tool calls, ngược lại dùng Assistant
                var addAssistantMessageResponse =
                    await _aiChatService.AddMessageAsync(
                        new AddMessageDto(
                            conversationData.Id,
                            messageRole,
                            assistantContent),
                        authInfo.CurrentUser.Id,
                        ct);

                Guid assistantMessageId = Guid.Empty;
                if (addAssistantMessageResponse.Success)
                {
                    assistantMessageId = addAssistantMessageResponse.Data;
                    _logger.LogInformation(
                        "Assistant message saved with ID: {MessageId}, ToolCalls: {Count}",
                        assistantMessageId,
                        toolCalls.Count);
                }
                else
                {
                    _logger.LogWarning(
                        "Failed to save assistant message: {Message}",
                        addAssistantMessageResponse.Message);
                }

                // Notify frontend
                var llmToolCalls =
                    toolCalls
                        .Select(call => new LlmToolCall
                        {
                            CallId = call.Id,
                            FunctionName = call.FunctionName,
                            FunctionArguments =
                                call.FunctionArguments
                        })
                        .ToList();

                yield return new LlmToolCallReady(
                    llmToolCalls);

                // Execute tools and save each tool call to DB
                foreach (var toolCall in toolCalls)
                {
                    ct.ThrowIfCancellationRequested();
                    string resultJson;

                    if (!_toolsByName.TryGetValue(
                        toolCall.FunctionName,
                        out var tool))
                    {
                        _logger.LogError(
                            "Unknown tool requested: {ToolName}",
                            toolCall.FunctionName);

                        resultJson =
                            JsonSerializer.Serialize(
                                new
                                {
                                    status = "error",
                                    message = "Công cụ không tồn tại."
                                });
                    }
                    else
                    {
                        try
                        {
                            resultJson =
                                await tool.ExecuteAsync(
                                    toolCall.FunctionArguments,
                                    authInfo,
                                    ct);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(
                                ex,
                                "Tool {ToolName} execution failed.",
                                toolCall.FunctionName);

                            resultJson =
                                JsonSerializer.Serialize(
                                    new
                                    {
                                        status = "error",
                                        message =
                                            "Thực thi công cụ thất bại."
                                    });
                        }
                    }

                    // Add tool result back to ChatClient history
                    messages.Add(
                        new ToolChatMessage(
                            toolCall.Id,
                            resultJson));

                    // Save tool call to DB with the assistant message ID
                    if (assistantMessageId != Guid.Empty)
                    {
                        var addToolCallResponse =
                            await _aiChatService.AddToolCallAsync(
                                assistantMessageId,
                                toolCall.Id,
                                toolCall.FunctionName,
                                toolCall.FunctionArguments.ToString(),
                                resultJson,
                                ct);

                        if (addToolCallResponse.Success)
                        {
                            _logger.LogInformation(
                                "Tool call saved: MessageId={MessageId}, Tool={ToolName}, Status={Status}",
                                assistantMessageId,
                                toolCall.FunctionName,
                                resultJson.Contains("\"status\":\"error\"") ? "error" : "success");
                        }
                        else
                        {
                            _logger.LogWarning(
                                "Failed to save tool call: {Message}",
                                addToolCallResponse.Message);
                        }
                    }
                }
                continue;
            }

            //Unexpected finish reason
            _logger.LogError(
                "Unexpected ChatClient finish reason: {FinishReason}",
                finishReason);

            yield return new LlmStreamError(
                "AI kết thúc phản hồi với trạng thái không xác định.");

            yield break;
        }

        // Maximum tool depth
        _logger.LogError(
            "Maximum tool call depth reached: {MaxDepth}",
            MaxToolCallDepth);

        yield return new LlmStreamError(
            "AI đã thực hiện quá nhiều bước xử lý.");
    }

    private bool CheckRateLimit(string userId)
    {
        var today = DateTime.UtcNow.Date;
        var cacheKey = $"ai_daily_calls_{userId}_{today:yyyyMMdd}";

        if (!_cache.TryGetValue<int>(cacheKey, out var callCount))
        {
            callCount = 0;
        }

        if (callCount >= MaxDailyAiCalls)
        {
            return false;
        }

        // Increment counter
        _cache.Set(cacheKey, callCount + 1, TimeSpan.FromDays(2));
        return true;
    }
}