namespace Modules.Posts.Models;

/// <summary>
/// Lưu trữ thông tin user đã xem post nào.
/// Unique constraint trên (UserId, PostId) để tránh duplicate records.
/// </summary>
public class PostView
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// User đã xem post.
    /// </summary>
    public required string UserId { get; set; }
    
    /// <summary>
    /// Post đã được xem.
    /// </summary>
    public required Guid PostId { get; set; }
    
    /// <summary>
    /// Thời điểm user xem post.
    /// </summary>
    public DateTime ViewedAt { get; set; }
    
    // Navigation property
    public Post Post { get; set; } = null!;
}
