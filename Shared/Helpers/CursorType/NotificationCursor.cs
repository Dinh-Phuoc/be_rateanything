namespace Shared.Helpers.CursorType;

public sealed record NotificationCursor(
    DateTime CreatedAt,
    Guid Id
);
