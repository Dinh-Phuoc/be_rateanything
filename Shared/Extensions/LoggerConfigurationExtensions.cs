using Serilog;
using Serilog.Configuration;

namespace Shared.Extensions;

public static class LoggerConfigurationExtensions
{
    public static LoggerConfiguration WriteToMySqlBatched(
        this LoggerSinkConfiguration sinkConfiguration,
        string connectionString)
    {
        var batchingSink = new Logging.MySqlBatchingSink(connectionString);

        var batchingOptions = new BatchingOptions
        {
            BatchSizeLimit = 50,
            BufferingTimeLimit = TimeSpan.FromSeconds(5),   // ← đổi tên từ "Period" thành "BufferingTimeLimit"
            EagerlyEmitFirstEvent = true,
            QueueLimit = 10000,
        };

        // ← Không cần "new PeriodicBatchingSink(...)" bọc lại nữa — gọi thẳng .Sink() với batchingOptions
        return sinkConfiguration.Sink(batchingSink, batchingOptions);
    }
}