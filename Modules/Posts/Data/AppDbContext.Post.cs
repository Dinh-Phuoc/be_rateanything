using Microsoft.EntityFrameworkCore;
using Modules.Posts.Models;

namespace Shared.Data;

public partial class AppDbContext
{
    public DbSet<Post> Posts { get; set; } = null!;
    public DbSet<PostComment> PostComments { get; set; } = null!;
    public DbSet<CommentReaction> CommentReactions { get; set; } = null!;
    public DbSet<PostReaction> PostReactions { get; set; } = null!;
    public DbSet<PostLink> PostLinks { get; set; } = null!;
    public DbSet<PostImage> PostImages { get; set; } = null!;
    public DbSet<Bookmark> Bookmarks { get; set; } = null!;
    public DbSet<PostView> PostViews { get; set; } = null!;
}