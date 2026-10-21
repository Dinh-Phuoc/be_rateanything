using Microsoft.EntityFrameworkCore;
using Modules.Notifications.Models;
using Shared.Data;

namespace Shared.Data;

public partial class AppDbContext
{
    public DbSet<Notification> Notifications { get; set; } = null!;
}
