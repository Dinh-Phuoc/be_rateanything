using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class PostReactionConfiguration
    : IEntityTypeConfiguration<PostReaction>
{
    public void Configure(EntityTypeBuilder<PostReaction> builder)
    {
        builder.HasKey(reaction => reaction.Id);

        builder.Property(reaction => reaction.Type)
            .IsRequired();

        builder.Property(reaction => reaction.CreatedAt)
            .IsRequired();

        // User -> Reaction
        builder.HasOne(reaction => reaction.User)
            .WithMany()
            .HasForeignKey(reaction => reaction.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Một user chỉ có 1 reaction trên 1 post
        builder.HasIndex(reaction => new
        {
            reaction.PostId,
            reaction.UserId
        })
        .IsUnique();

        // Query reactions của một user
        builder.HasIndex(reaction => reaction.UserId);
    }
}