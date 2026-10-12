using System.Text.Json;
using Modules.Llm.Interfaces;
using Modules.Posts.Interfaces;
using OpenAI.Responses;
using Shared.Provider;

namespace Modules.Llm.Tools;

public class CreatePostTool : IAiTool
{
    private readonly IPostService _postService;
    private readonly string _baseFrontEndUrl;

    public CreatePostTool(IPostService postService, IConfiguration configuration)
    {
        _postService = postService;
        _baseFrontEndUrl = configuration["App:BaseFrontEndUrl"] ?? "http://localhost:3000";
    }

    public string FunctionName => "create_post";

    public AiToolDefinition Definition => new(
        FunctionName: FunctionName,
        FunctionParameters: BinaryData.FromString("""
        {
            "type": "object",
            "properties": {
                "content": { "type": "string" },
                "rating": { "type": "integer", "minimum": 1, "maximum": 5 },
                "images": { "type": "array", "items": { "type": "string" } },
                "links": { "type": "array", "items": { "type": "string" } }
            },
            "required": ["content"]
        }
        """),
        StrictModeEnabled: true,
        FunctionDescription: "Đăng bài đánh giá THẬT lên hệ thống. CHỈ gọi khi user đã xác nhận rõ ràng đồng ý đăng trong tin nhắn gần nhất. Không gọi khi đang bàn bạc/góp ý nội dung."
    );

    private record Args(string Content, decimal Rating, ICollection<PostImageDto> Images, ICollection<PostLinkDto> Links);

    public async Task<string> ExecuteAsync(BinaryData arguments, AuthInfo authInfo, CancellationToken ct)
    {
        var args = JsonSerializer.Deserialize<Args>(
                    arguments.ToString(),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }
                );
        if (args is null)
        {
            return JsonSerializer.Serialize(new { status = "error", message = "Tham số không hợp lệ" });
        }

        var dto = new CreatePostDto
        {
            Content = args.Content,
            Rating = args.Rating,
            Images = args.Images,
            Links = args.Links
        };

        var response = await _postService.CreatePostAsync(dto, authInfo);

        if (!response.Success)
        {
            return JsonSerializer.Serialize(new { status = "error", message = response.Message });
        }

        var postId = response.Data;
        return JsonSerializer.Serialize(new { status = "created", postUrl = $"{_baseFrontEndUrl}/connoisseur/{authInfo.CurrentUser.Id}/{postId}" });
    }
}