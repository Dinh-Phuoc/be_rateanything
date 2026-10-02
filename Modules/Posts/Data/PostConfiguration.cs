using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.HasKey(post => post.Id);

        builder.Property(post => post.Id)
            .ValueGeneratedOnAdd();

        // Properties
        builder.Property(post => post.AuthorId)
            .IsRequired();

        builder.Property(post => post.Content)
            .IsRequired()
            .HasMaxLength(3000);

        builder.Property(post => post.Rating)
            .IsRequired(false)
            .HasPrecision(2, 1)
            .HasDefaultValue(null);

        builder.Property(post => post.LikeCount)
            .HasDefaultValue(0);

        builder.Property(post => post.DislikeCount)
            .HasDefaultValue(0);

        builder.Property(post => post.CommentCount)
            .HasDefaultValue(0);

        builder.Property(post => post.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime(6)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

        // Relationships
        // Post -> AppUser
        builder.HasOne(post => post.Author)
            .WithMany()
            .HasForeignKey(post => post.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Post -> Bookmark
        builder.HasMany(post => post.Bookmarks)
            .WithOne(bookmark => bookmark.Post)
            .HasForeignKey(bookmark => bookmark.PostId)
            .OnDelete(DeleteBehavior.Restrict);

        // Post -> PostReaction
        builder.HasMany(post => post.Reactions)
            .WithOne()
            .HasForeignKey(reaction => reaction.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        // Post -> PostImage
        builder.HasMany(post => post.Images)
            .WithOne()
            .HasForeignKey(image => image.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        // Post -> PostLink
        builder.HasMany(post => post.Links)
            .WithOne()
            .HasForeignKey(link => link.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        // Post -> PostComment
        builder.HasMany(post => post.Comments)
            .WithOne()
            .HasForeignKey(comment => comment.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(post => new
        {
            post.AuthorId,
            post.CreatedAt
        });

        builder.HasIndex(post => new
        {
            post.Id,
            post.CreatedAt
        });

        // Soft Delete
        builder.HasQueryFilter(post => post.DeletedAt == null);
    }
}