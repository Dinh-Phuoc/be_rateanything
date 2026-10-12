using Shared.Provider;

namespace Modules.Llm.Interfaces;

public interface IAiTool
{
    AiToolDefinition Definition { get; }

    Task<string> ExecuteAsync(
        BinaryData arguments,
        AuthInfo authInfo,
        CancellationToken ct);
}

public sealed record AiToolDefinition(
    string FunctionName,
    string FunctionDescription,
    BinaryData FunctionParameters,
    bool StrictModeEnabled

);