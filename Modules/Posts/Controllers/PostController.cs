using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Posts.DTOs;
using Modules.Posts.Interfaces;
using Modules.Posts.Models;
using Shared.Common;
using Shared.Provider;

namespace Modules.Posts.Controllers;

[ApiController]
[Route("/posts")]
public class PostController : ControllerBase
{
    private readonly IPostService _postService;
    private AuthInfo? AuthInfo => HttpContext.Items["AuthInfo"] as AuthInfo;

    public PostController(IPostService postService)
    {
        _postService = postService;
    }

    [Authorize]
    [HttpPost("create")]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostDto dto)
    {
        var response = await _postService.CreatePostAsync(dto, AuthInfo!);
        return response.ToActionResult();
    }

    [HttpGet]
    public async Task<IActionResult> GetPosts([FromQuery] ClientQuery clientQuery)
    {
        if (AuthInfo is not null)
        {
            var response = await _postService.GetPostsAsync(clientQuery, AuthInfo);
            return response.ToActionResult();
        }
        else
        {
            var response = await _postService.GetPostsPublicAsync(clientQuery);
            return response.ToActionResult();
        }
    }

    [Authorize]
    [HttpPost("react/{postId}")]
    public async Task<IActionResult> React([FromRoute] Guid postId, [FromBody] ReactToPostDto reactionType)
    {
        var response = await _postService.ReactAsync(postId, reactionType, AuthInfo!);
        return response.ToActionResult();
    }
}