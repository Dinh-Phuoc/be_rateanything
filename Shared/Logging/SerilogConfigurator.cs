namespace Shared.Logging;

using Serilog;
using Serilog.Events;
using Serilog.Debugging;
using System.Collections.Immutable;
using X.Serilog.Sinks.Telegram.Extensions;
using X.Serilog.Sinks.Telegram.Configuration;
using X.Serilog.Sinks.Telegram.Batch.Rules;
using Shared.Extensions;


public static class SerilogConfigurator
{
    public static void Configure()
    {
        SelfLog.Enable(msg => Console.Error.WriteLine($"[Serilog SelfLog] {msg}"));

        var connectionStringForLog = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? throw new InvalidOperationException("Connection string not found");

        var telegramBotToken = Environment.GetEnvironmentVariable("Telegram__BotToken");
        var telegramChatId = Environment.GetEnvironmentVariable("Telegram__ChatId");

        var loggerConfig = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
            .WriteTo.WriteToMySqlBatched(connectionStringForLog);

        if (!string.IsNullOrEmpty(telegramBotToken) && !string.IsNullOrEmpty(telegramChatId))
        {
            loggerConfig = loggerConfig.WriteTo.Telegram(config =>
            {
                config.Token = telegramBotToken;
                config.ChatId = telegramChatId;
                config.Mode = LoggingMode.Logs;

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
            }, null!, LogEventLevel.Warning);

            loggerConfig = loggerConfig.WriteTo.Telegram(config =>
            {
                config.Token = telegramBotToken;
                config.ChatId = telegramChatId;
                config.Mode = LoggingMode.Logs;
                config.BatchPostingLimit = 1;

                config.FormatterConfiguration = new FormatterConfiguration
                {
                    UseEmoji = true,
                    ReadableApplicationName = "RateAnything API",
                    IncludeException = true,
                    IncludeProperties = false,
                };
            }, null!, LogEventLevel.Fatal);
        }

        Log.Logger = loggerConfig.CreateLogger();
    }
}