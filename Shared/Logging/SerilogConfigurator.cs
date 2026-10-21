namespace Shared.Logging;

using Serilog;
using Serilog.Events;
using Serilog.Debugging;
using System.Collections.Immutable;
using X.Serilog.Sinks.Telegram.Extensions;
using X.Serilog.Sinks.Telegram.Configuration;
using X.Serilog.Sinks.Telegram.Batch.Rules;
using Shared.Extensions;
using Serilog.Core;

public static class SerilogConfigurator
{
    public static void Configure()
    {
        SelfLog.Enable(msg => Console.Error.WriteLine($"[Serilog SelfLog] {msg}"));

        var connectionStringForLog = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Connection string not found");

        var telegramBotToken = Environment.GetEnvironmentVariable("Telegram__BotToken");
        var telegramChatId = Environment.GetEnvironmentVariable("Telegram__ChatId");

        var levelSwitch = new LoggingLevelSwitch(LogEventLevel.Information);

        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.ControlledBy(levelSwitch)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
            .WriteTo.File(
                "Logs/log-.txt",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                fileSizeLimitBytes: 50_000_000,
                rollOnFileSizeLimit: true)
            .WriteTo.Async(a => a.Logger(lc => lc
                .Filter.ByIncludingOnly(e => e.Level >= LogEventLevel.Warning)
                .WriteTo.WriteToMySqlBatched(connectionStringForLog)));

        // Gửi thông báo lỗi đến Telegram
        if (!string.IsNullOrEmpty(telegramBotToken) && !string.IsNullOrEmpty(telegramChatId))
        {
            loggerConfig = loggerConfig.WriteTo.Telegram(config =>
            {
                config.Token = telegramBotToken;
                config.ChatId = telegramChatId;
                config.Mode = LoggingMode.Logs;
                config.BatchPostingLimit = 1;

                config.BatchEmittingRulesConfiguration = new BatchEmittingRulesConfiguration
                {
                    RuleCheckPeriod = TimeSpan.FromSeconds(10),
                    BatchProcessingRules = new List<IRule>
                    {
                        new BatchSizeRule(config.LogsAccessor, 50),
                        new OncePerTimeRule(TimeSpan.FromMinutes(1)),
                    }.ToImmutableList(),
                };

                config.FormatterConfiguration = new FormatterConfiguration
                {
                    UseEmoji = true,
                    ReadableApplicationName = "RateAnything API",
                    IncludeException = true,
                    IncludeProperties = false,
                };
            }, null!, LogEventLevel.Error);
        }

        Log.Logger = loggerConfig.CreateLogger();
    }
}