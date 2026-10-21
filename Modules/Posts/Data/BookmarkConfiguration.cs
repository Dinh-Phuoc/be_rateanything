using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Posts.Models;

namespace Modules.Posts.Configurations;

public class BookmarkConfiguration
    : IEntityTypeConfiguration<Bookmark>
{
    public void Configure(EntityTypeBuilder<Bookmark> builder)
    {
        builder.ToTable("Bookmarks");

        builder.HasKey(bookmark => bookmark.Id);

        builder.Property(bookmark => bookmark.CreatedAt)
            .IsRequired();

        // Một user chỉ bookmark một post một lần
        builder.HasIndex(bookmark => new
        {
            bookmark.PostId,
            bookmark.UserId
        })
        .IsUnique();

        builder.HasIndex(bookmark => bookmark.UserId);
    }
}