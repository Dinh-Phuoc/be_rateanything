using Microsoft.EntityFrameworkCore;
using Modules.AiChat.Models;

namespace Shared.Data;
public partial class AppDbContext
{
    public DbSet<AiConversation> AiConversations { get; set; } = null!;
    public DbSet<AiMessage> AiMessages { get; set; } = null!;
    public DbSet<AiToolCall> AiToolCalls { get; set; } = null!;
}