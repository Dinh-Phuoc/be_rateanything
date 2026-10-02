using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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
    private readonly ILogger<PostController> _logger;
    private AuthInfo? AuthInfo => HttpContext.Items["AuthInfo"] as AuthInfo;

    public PostController(IPostService postService, ILogger<PostController> logger)
    {
        _postService = postService;
        _logger = logger;
    }

    [Authorize]
    [HttpPost("create")]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostDto dto)
    {
        var response = await _postService.CreatePostAsync(dto, AuthInfo!);
        return response.ToActionResult();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetPostById([FromRoute] Guid id)
    {
        var response = await _postService.GetPostByIdAsync(id, AuthInfo!);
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
    [EnableRateLimiting("TogglePolicy")]
    [HttpPost("react/{postId}")]
    public async Task<IActionResult> React([FromRoute] Guid postId, [FromBody] ReactToPostDto reactionType)
    {
        var response = await _postService.ReactAsync(postId, reactionType, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [EnableRateLimiting("TogglePolicy")]
    [HttpPost("bookmark/{postId}")]
    public async Task<IActionResult> Bookmark([FromRoute] Guid postId, [FromBody] BookmarkedDto dto)
    {
        var response = await _postService.BookmarkPostAsync(postId, dto.IsBookmarked, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [HttpGet("bookmarks")]
    public async Task<IActionResult> GetBookmarks([FromQuery] ClientQuery clientQuery)
    {
        var response = await _postService.GetBookmarksAsync(clientQuery, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [HttpGet("links")]
    public async Task<IActionResult> GetLinks([FromQuery] ClientQuery clientQuery)
    {
        var response = await _postService.GetLinksAsync(clientQuery, AuthInfo!);
        return response.ToActionResult();
    }
}