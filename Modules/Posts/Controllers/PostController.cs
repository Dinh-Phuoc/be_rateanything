using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Modules.Posts.DTOs;
using Modules.Posts.Interfaces;
using Modules.Posts.Models;
using Shared.Common;
using Shared.Provider;

namespace Modules.Posts.Controllers;

[Authorize]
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

    // Posts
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
        var response = await _postService.GetPostsAsync(clientQuery, AuthInfo);
        return response.ToActionResult();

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

    // Comments
    [Authorize]
    [HttpGet("comments/{postId}")]
    public async Task<IActionResult> GetPostComments([FromRoute] Guid postId, [FromQuery] ClientQuery clientQuery)
    {
        var response = await _postService.GetPostCommentsAsync(postId, clientQuery, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [HttpGet("comments/replies/{parentCommentId}")]
    public async Task<IActionResult> GetRepliesByParentCommentId([FromRoute] Guid parentCommentId, [FromQuery] ClientQuery clientQuery)
    {
        var response = await _postService.GetRepliesByParentCommentIdAsync(parentCommentId, clientQuery, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [HttpPost("comments/{postId}")]
    public async Task<IActionResult> CreatePostComment([FromRoute] Guid postId, [FromBody] CreatePostCommentDto dto)
    {
        var response = await _postService.CreatePostCommentAsync(postId, dto, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [HttpDelete("comments/{postId}/{commentId}")]
    public async Task<IActionResult> DeletePostComment([FromRoute] Guid postId, [FromRoute] Guid commentId)
    {
        var response = await _postService.DeletePostCommentAsync(commentId, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [EnableRateLimiting("TogglePolicy")]
    [HttpPost("comments/{commentId}/react")]
    public async Task<IActionResult> ReactToComment([FromRoute] Guid commentId, [FromBody] ReactToCommentDto dto)
    {
        var response = await _postService.ReactToCommentAsync(commentId, dto, AuthInfo!);
        return response.ToActionResult();
    }

    [Authorize]
    [HttpPost("view/{postId}")]
    public async Task<IActionResult> MarkPostViewed([FromRoute] Guid postId)
    {
        var response = await _postService.MarkPostViewedAsync(postId, AuthInfo!);
        return response.ToActionResult();
    }
}