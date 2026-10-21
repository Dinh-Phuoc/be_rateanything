using Microsoft.EntityFrameworkCore;
using Modules.Auth.Models;

namespace Shared.Data;

public partial class AppDbContext
{
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
}