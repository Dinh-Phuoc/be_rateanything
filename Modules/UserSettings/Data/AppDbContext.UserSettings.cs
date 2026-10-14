using Microsoft.EntityFrameworkCore;
using Shared.Data;

namespace Shared.Data;

public partial class AppDbContext
{
    public DbSet<Modules.UserSettings.Models.UserSettings> UserSettings { get; set; } = null!;
}
