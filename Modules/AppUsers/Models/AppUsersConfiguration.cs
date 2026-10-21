using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Modules.AppUsers.Models;

public class AppDbContextAppUsers : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.UserName).IsRequired();
        builder.Property(u => u.Email).IsRequired();
    }
}