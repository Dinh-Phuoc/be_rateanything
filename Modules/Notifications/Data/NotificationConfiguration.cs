using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Notifications.Models;

namespace Modules.Notifications.Data;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Id)
            .ValueGeneratedOnAdd();

        builder.Property(n => n.Type)
            .IsRequired();

        // JSON column for metadata
        builder.Property(n => n.Metadata)
            .IsRequired()
            .HasColumnType("json");

        builder.Property(n => n.IsRead)
            .HasDefaultValue(false);

        builder.Property(n => n.CreatedAt)
            .IsRequired();

        // Composite index for common queries: recipient + unread + newest first
        builder.HasIndex(n => new { n.RecipientUserId, n.IsRead, n.CreatedAt })
            .HasDatabaseName("IX_Notifications_RecipientUserId_IsRead_CreatedAt")
            .IsDescending(false, false, true);

        // Index for recipient-based lists
        builder.HasIndex(n => new { n.RecipientUserId, n.CreatedAt })
            .HasDatabaseName("IX_Notifications_RecipientUserId_CreatedAt")
            .IsDescending(false, true);

        // Relationships
        builder.HasOne(n => n.RecipientUser)
            .WithMany()
            .HasForeignKey(n => n.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        builder.HasOne(n => n.ActorUser)
            .WithMany()
            .HasForeignKey(n => n.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
