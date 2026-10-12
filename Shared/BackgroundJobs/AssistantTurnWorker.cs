using System.Threading.Channels;
using Modules.AiChat.Interfaces;
using OpenAI.Chat;

namespace Modules.Llm.BackgroundJobs;

public record PersistAssistantTurnJob(
    Guid ConversationId,
    string UserId,
    string AssistantContent,
    string? ResponseId
);

public interface IAssistantTurnQueue
{
    ValueTask EnqueueAsync(PersistAssistantTurnJob job, CancellationToken ct = default);
    IAsyncEnumerable<PersistAssistantTurnJob> DequeueAllAsync(CancellationToken ct = default);
}

public class AssistantTurnQueue : IAssistantTurnQueue
{
    private readonly Channel<PersistAssistantTurnJob> _channel = Channel.CreateBounded<PersistAssistantTurnJob>(
        new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(PersistAssistantTurnJob job, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(job, ct);

    public IAsyncEnumerable<PersistAssistantTurnJob> DequeueAllAsync(CancellationToken ct = default) =>
        _channel.Reader.ReadAllAsync(ct);
}

public class AssistantTurnWorker : BackgroundService
{
    private readonly IAssistantTurnQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AssistantTurnWorker> _logger;

    public AssistantTurnWorker(IAssistantTurnQueue queue, IServiceScopeFactory scopeFactory, ILogger<AssistantTurnWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.DequeueAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var aiChatService = scope.ServiceProvider.GetRequiredService<IAiChatService>();

                var addMessageResponse = await aiChatService.AddMessageAsync(
                    new AddMessageDto(job.ConversationId, ChatMessageRole.Assistant, job.AssistantContent),
                   job.UserId, stoppingToken);

                if (!addMessageResponse.Success)
                {
                    _logger.LogError(addMessageResponse.Message!,
                    "Failed to add message to conversation {ConversationId}",
                     job.ConversationId);

                    continue;
                }

                if (job.ResponseId is not null)
                {
                    var updateConversationResponse = await aiChatService.UpdateConversationAsync(
                        job.ConversationId,
                        new UpdateConversationDto(PreviousResponseId: job.ResponseId, Title: null),
                        job.UserId, stoppingToken);

                    if (!updateConversationResponse.Success)
                    {
                        _logger.LogError(updateConversationResponse.Message!, "Failed to update conversation {ConversationId}", job.ConversationId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to persist assistant turn for conversation {ConversationId}", job.ConversationId);
            }
        }
    }
}