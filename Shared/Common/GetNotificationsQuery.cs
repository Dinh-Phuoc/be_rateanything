namespace Shared.Common;

public class GetNotificationsQuery
{
    public string? Cursor { get; set; }
    public int Limit { get; set; } = 20;
}
