namespace Modules.AppUsers.DTOs;
public class ProfileResponseDto
{
    public required string Id { get; set; }
    public required string FullName { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required string AvatarUrl { get; set; }
}