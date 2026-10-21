using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class PostImageConfiguration
    : IEntityTypeConfiguration<PostImage>
{
    public void Configure(EntityTypeBuilder<PostImage> builder)
    {
        builder.ToTable("PostImages");

        builder.HasKey(image => image.Id);

        builder.Property(image => image.Url)
            .IsRequired()
            .HasMaxLength(2048);

        builder.Property(image => image.PublicId)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(image => image.Width)
            .IsRequired();

        builder.Property(image => image.Height)
            .IsRequired();

        builder.Property(image => image.CreatedAt)
            .IsRequired();

        builder.HasIndex(image => image.PostId);
    }
}