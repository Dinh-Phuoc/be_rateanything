#pragma warning disable OPENAI001

using OpenAI.Responses;
using Modules.Llm.DTOs;
using Shared.Provider;
using OpenAI.Chat;

namespace Modules.Llm.Interfaces;

public interface ILlmService
{
    IAsyncEnumerable<LlmStreamEvent> RespondStreamAsync(
        ChatRequestDto request,
        AuthInfo authInfo,
        CancellationToken ct = default);
}

public sealed record LlmMessage(
    ChatMessageRole Role,
    string? Content = null,
    IReadOnlyList<LlmToolCall>? ToolCalls = null,
    string? ToolCallId = null
);

public class LlmToolCall
{
    public required string CallId { get; set; }
    public required string FunctionName { get; set; }
    public required BinaryData FunctionArguments { get; set; }
}

public sealed class LlmChatResponse
{
    public required string Content { get; init; }
    public IReadOnlyList<LlmToolCall> ToolCalls { get; init; } = [];
    public string? FinishReason { get; init; }
}

public abstract record LlmStreamEvent;
public sealed record LlmTextDelta(string Content) : LlmStreamEvent;
public sealed record LlmToolCallReady(IReadOnlyList<LlmToolCall> ToolCalls) : LlmStreamEvent;
public sealed record LlmDone(string ResponseId) : LlmStreamEvent;
public sealed record LlmStreamError(string Message) : LlmStreamEvent;
