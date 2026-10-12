using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.AiChat.Models;

namespace Modules.AiChat.Data.Configurations;

public class AiToolCallConfiguration
    : IEntityTypeConfiguration<AiToolCall>
{
    public void Configure(EntityTypeBuilder<AiToolCall> builder)
    {
        builder.ToTable("AiToolCalls");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.MessageId)
            .IsRequired();

        builder.Property(x => x.ToolCallId)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.FunctionName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.ArgumentsJson)
            .IsRequired()
            .HasColumnType("longtext");

        builder.Property(x => x.ResultJson)
            .HasColumnType("longtext");

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasOne(x => x.Message)
            .WithMany(x => x.ToolCalls)
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ToolCallId);
    }
}