using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Modules.Llm.Interfaces;
using Modules.Llm.DTOs;
using Shared.Provider;
using Microsoft.AspNetCore.Authorization;

namespace Modules.Llm.Controllers;

[Authorize]
[ApiController]
[Route("/ai")]
public class LlmController : ControllerBase
{
    private readonly ILlmService _llmService;
    private readonly ILogger<LlmController> _logger;
    private AuthInfo AuthInfo => HttpContext.Items["AuthInfo"] as AuthInfo ?? throw new UnauthorizedAccessException();
    public LlmController(ILlmService llmService, ILogger<LlmController> logger)
    {
        _llmService = llmService;
        _logger = logger;
    }

    [HttpPost("chat-stream")]
    public async Task ChatStream([FromBody] ChatRequestDto request, CancellationToken ct)
    {
        try
        {
            Response.Headers.Append("Content-Type", "text/event-stream");
            Response.Headers.Append("Cache-Control", "no-cache");

            await foreach (var evt in _llmService.RespondStreamAsync(request, AuthInfo, ct: ct))
            {
                var payload = evt switch
                {
                    LlmTextDelta d => JsonSerializer.Serialize(new { type = "text", content = d.Content }),
                    LlmToolCallReady t => JsonSerializer.Serialize(new { type = "tool_calls", calls = t.ToolCalls.Select(tc => new { tc.CallId, tc.FunctionName }) }),
                    LlmDone done => JsonSerializer.Serialize(new { type = "done", responseId = done.ResponseId }),
                    LlmStreamError e => JsonSerializer.Serialize(new { type = "error", message = e.Message }),
                    _ => null,
                };

                if (payload is not null)
                {
                    await Response.WriteAsync($"data: {payload}\n\n", ct);
                    await Response.Body.FlushAsync(ct);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Client disconnect / request cancelled.
            // Không cần gửi error về client.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while streaming AI response");

            // Nếu response vẫn còn khả năng ghi thì gửi SSE error.
            if (!Response.HasStarted)
            {
                Response.StatusCode = StatusCodes.Status500InternalServerError;
            }
            else
            {
                var payload = JsonSerializer.Serialize(new
                {
                    type = "error",
                    message = "Có lỗi xảy ra khi xử lý yêu cầu AI."
                });

                await Response.WriteAsync($"data: {payload}\n\n");
                await Response.Body.FlushAsync();
            }
        }
    }
}