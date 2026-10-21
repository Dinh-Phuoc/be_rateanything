namespace Shared.Helpers.CursorType;

public sealed record BookmarkCursor(
    DateTime CreatedAt,
    Guid Id
);
