using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Shared.Audit;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.OldValues).HasColumnType("json");
        builder.Property(a => a.NewValues).HasColumnType("json");
        builder.Property(a => a.ChangedFields).HasColumnType("json");

        builder.HasIndex(a => new { a.EntityName, a.EntityId });
        builder.HasIndex(a => a.ChangedByUserId);
        builder.HasIndex(a => a.ChangedAt);
    }
}