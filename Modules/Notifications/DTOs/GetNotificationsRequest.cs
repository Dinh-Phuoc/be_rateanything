namespace Modules.Notifications.DTOs;

public class GetNotificationsRequest
{
    public string? Cursor { get; set; }
    public int Limit { get; set; } = 20;
}
