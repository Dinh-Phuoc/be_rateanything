using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class CommentReactionConfiguration
    : IEntityTypeConfiguration<CommentReaction>
{
    public void Configure(EntityTypeBuilder<CommentReaction> builder)
    {
        builder.ToTable("CommentReactions");

        builder.HasKey(r => r.Id);

        // User -> CommentReactions
        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Comment -> CommentReactions
        builder.HasOne(r => r.Comment)
            .WithMany(c => c.Reactions)
            .HasForeignKey(r => r.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraint: one user can only have one reaction per comment
        builder.HasIndex(r => new { r.CommentId, r.UserId })
            .IsUnique();

        builder.HasIndex(r => r.CommentId);
        builder.HasIndex(r => r.UserId);
    }
}
