using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class PostCommentConfiguration
    : IEntityTypeConfiguration<PostComment>
{
    public void Configure(EntityTypeBuilder<PostComment> builder)
    {
        builder.ToTable("PostComments");

        builder.HasKey(comment => comment.Id);

        builder.Property(comment => comment.Content)
            .IsRequired()
            .HasMaxLength(3000);

        builder.Property(comment => comment.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime(6)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

        // User -> Comments
        builder.HasOne(comment => comment.User)
            .WithMany()
            .HasForeignKey(comment => comment.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Parent -> Replies
        builder.HasOne(comment => comment.Parent)
            .WithMany()
            .HasForeignKey(comment => comment.ParentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(comment => comment.DeletedAt == null);

        builder.HasIndex(comment => new
        {
            comment.PostId,
            comment.CreatedAt
        });

        builder.HasIndex(comment => comment.ParentId);
    }
}