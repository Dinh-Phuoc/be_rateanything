namespace Shared.Helpers.CursorType;

public sealed record PostCursor(
    DateTime CreatedAt,
    Guid Id
);
