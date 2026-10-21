namespace Modules.AppUsers.DTOs;
public class ProfileResponseDto
{
    public required string Id { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required string AvatarUrl { get; set; }
}