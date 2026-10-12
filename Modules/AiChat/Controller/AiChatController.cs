using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.AiChat.Interfaces;
using Shared.Common;
using Shared.Provider;

[Authorize]
[ApiController]
[Route("/ai-chat")]
public class AiChatController : ControllerBase
{
    private readonly IAiChatService _aiChatService;
    private AuthInfo? AuthInfo => HttpContext.Items["AuthInfo"] as AuthInfo;
    public AiChatController(IAiChatService aiChatService)
    {
        _aiChatService = aiChatService;
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations([FromQuery] ClientQuery query)
    {
        var response = await _aiChatService.GetConversationsAsync(query, AuthInfo!);
        return response.ToActionResult();
    }

    [HttpGet("messages")]
    public async Task<IActionResult> GetMessages([FromQuery] ClientQuery clientQuery)
    {
        var response = await _aiChatService.GetMessagesAsync(clientQuery, AuthInfo!, CancellationToken.None);
        return response.ToActionResult();
    }

}