namespace Shared.Helpers.CursorType;

/// <summary>
/// Cursor cho feed posts với view status.
/// Để pagination deterministic khi ưu tiên unviewed posts.
/// </summary>
public sealed record PostFeedCursor(
    bool IsViewed,
    DateTime CreatedAt,
    Guid Id
);
