using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class PostLinkConfiguration
    : IEntityTypeConfiguration<PostLink>
{
    public void Configure(EntityTypeBuilder<PostLink> builder)
    {
        builder.ToTable("PostLinks");

        builder.HasKey(link => link.Id);

        builder.Property(link => link.Type)
            .IsRequired();

        builder.Property(link => link.Url)
            .IsRequired()
            .HasMaxLength(2048);

        builder.HasIndex(link => link.PostId);
    }
}