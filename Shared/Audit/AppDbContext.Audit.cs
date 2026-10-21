using Microsoft.EntityFrameworkCore;
using Shared.Audit;

namespace Shared.Data;
public partial class AppDbContext
{
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
}