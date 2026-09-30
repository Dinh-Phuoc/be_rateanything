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
            BufferingTimeLimit = TimeSpan.FromSeconds(5),
            EagerlyEmitFirstEvent = true,
            QueueLimit = 10000,
        };

        return sinkConfiguration.Sink(batchingSink, batchingOptions);
    }
}