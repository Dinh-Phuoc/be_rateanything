using Microsoft.EntityFrameworkCore;
using Modules.Uploads.Models;

namespace Shared.Data;
public partial class AppDbContext
{
    public DbSet<UploadedAsset> UploadedAssets { get; set; } = null!;
}