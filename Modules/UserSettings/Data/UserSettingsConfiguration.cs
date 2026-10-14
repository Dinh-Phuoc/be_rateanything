using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Modules.UserSettings.Data;

public class UserSettingsConfiguration : IEntityTypeConfiguration<Models.UserSettings>
{
    public void Configure(EntityTypeBuilder<Models.UserSettings> builder)
    {
        builder.ToTable("UserSettings");

        // Composite primary key
        builder.HasKey(us => new { us.UserId, us.Type });

        // JSON column for settings
        builder.Property(us => us.Settings)
            .HasColumnType("json")
            .IsRequired();

        // Timestamps
        builder.Property(us => us.CreatedAt)
            .IsRequired();

        builder.Property(us => us.UpdatedAt);

        // Relationship with AppUser
        builder.HasOne(us => us.User)
            .WithMany()
            .HasForeignKey(us => us.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}
