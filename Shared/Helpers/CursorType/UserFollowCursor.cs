namespace Shared.Helpers;

public class UserFollowCursor
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string AvatarUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public UserFollowCursor() { }

    public UserFollowCursor(Guid id, string userName, string avatarUrl, DateTime createdAt)
    {
        Id = id;
        UserName = userName;
        AvatarUrl = avatarUrl;
        CreatedAt = createdAt;
    }
}
