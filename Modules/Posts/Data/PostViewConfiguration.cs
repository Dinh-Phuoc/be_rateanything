using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class PostViewConfiguration : IEntityTypeConfiguration<PostView>
{
    public void Configure(EntityTypeBuilder<PostView> builder)
    {
        builder.HasKey(view => view.Id);

        builder.Property(view => view.Id)
            .ValueGeneratedOnAdd();

        builder.Property(view => view.UserId)
            .IsRequired();

        builder.Property(view => view.PostId)
            .IsRequired();

        builder.Property(view => view.ViewedAt)
            .IsRequired()
            .HasColumnType("datetime(6)")
            .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

        // Relationship
        builder.HasOne(view => view.Post)
            .WithMany()
            .HasForeignKey(view => view.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraint trên (UserId, PostId) để tránh duplicate views
        builder.HasIndex(view => new { view.UserId, view.PostId })
            .IsUnique();

        // Index để query nhanh khi check viewed posts trong feed
        builder.HasIndex(view => view.UserId);
    }
}
