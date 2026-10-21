namespace Modules.Posts.Models;

public enum PostLinkType
{
    GoogleMaps,
    GrabFood,
    ShopeeFood,
    Website,
    Facebook,
    Instagram,
    TikTok,
    Youtube,
    Other
}

public class PostLink
{
    public required Guid Id { get; set; }

    public required Guid PostId { get; set; }

    public required PostLinkType Type { get; set; }

    public required string Url { get; set; }
}