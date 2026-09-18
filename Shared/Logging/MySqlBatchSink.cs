using System.Text.Json;
using MySqlConnector;
using Serilog.Core;
using Serilog.Events;

namespace Shared.Logging;

public class MySqlBatchingSink : IBatchedLogEventSink
{
    private readonly string _connectionString;

    public MySqlBatchingSink(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task EmitBatchAsync(IReadOnlyCollection<LogEvent> batch)
    {
        if (!batch.Any()) return;

        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            foreach (var logEvent in batch)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Logs (Timestamp, Level, Message, Exception, Properties, SourceContext, RequestPath, UserId)
                    VALUES (@Timestamp, @Level, @Message, @Exception, @Properties, @SourceContext, @RequestPath, @UserId)";

                var properties = logEvent.Properties.ToDictionary(p => p.Key, p => p.Value.ToString());

                command.Parameters.AddWithValue("@Timestamp", logEvent.Timestamp.UtcDateTime);
                command.Parameters.AddWithValue("@Level", logEvent.Level.ToString());
                command.Parameters.AddWithValue("@Message", logEvent.RenderMessage());
                command.Parameters.AddWithValue("@Exception", (object?)logEvent.Exception?.ToString() ?? DBNull.Value);
                command.Parameters.AddWithValue("@Properties", JsonSerializer.Serialize(properties));
                command.Parameters.AddWithValue("@SourceContext",
                    logEvent.Properties.TryGetValue("SourceContext", out var sc) ? sc.ToString().Trim('"') : (object)DBNull.Value);
                command.Parameters.AddWithValue("@RequestPath",
                    logEvent.Properties.TryGetValue("RequestPath", out var rp) ? rp.ToString().Trim('"') : (object)DBNull.Value);
                command.Parameters.AddWithValue("@UserId",
                    logEvent.Properties.TryGetValue("UserId", out var uid) ? uid.ToString().Trim('"') : (object)DBNull.Value);

                await command.ExecuteNonQueryAsync();
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[MySqlBatchingSink] Failed to write logs to database: {ex.Message}");
        }
    }

    public Task OnEmptyBatchAsync() => Task.CompletedTask;
}