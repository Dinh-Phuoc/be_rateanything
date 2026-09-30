using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Uploads.Models;

public class UploadAssetConfiguration : IEntityTypeConfiguration<UploadedAsset>
{
    public void Configure(EntityTypeBuilder<UploadedAsset> builder)
    {
        builder.ToTable("UploadAssets");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedOnAdd();
        builder.Property(e => e.PublicId).IsRequired();
        builder.Property(e => e.Url).IsRequired();
        builder.Property(e => e.Width).IsRequired();
        builder.Property(e => e.Height).IsRequired();
        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.Name).IsRequired().HasMaxLength(255);
        builder.HasIndex(e => e.PublicId).IsUnique();
        builder.Property(e => e.HashImage).IsRequired().HasMaxLength(255);
        builder.HasIndex(e => e.HashImage).IsUnique();
    }
}