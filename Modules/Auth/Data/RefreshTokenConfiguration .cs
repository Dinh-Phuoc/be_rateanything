using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Auth.Models;

namespace Modules.Auth.Data;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(rt => rt.Token).HasMaxLength(88).IsRequired();

        builder.HasIndex(rt => rt.Token).IsUnique();

        builder.HasOne(rfToken => rfToken.AppUser)
            .WithMany()
            .HasForeignKey(rfToken => rfToken.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}