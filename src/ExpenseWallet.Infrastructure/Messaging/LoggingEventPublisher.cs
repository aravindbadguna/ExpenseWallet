using System.Text.Json;
using ExpenseWallet.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace ExpenseWallet.Infrastructure.Messaging;

public class LoggingEventPublisher : IEventPublisher
{
    private readonly ILogger<LoggingEventPublisher> _logger;

    public LoggingEventPublisher(ILogger<LoggingEventPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync<T>(string topicOrQueueName, T message, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "[Event:{Queue}] Published {EventType}: {Payload}",
            topicOrQueueName,
            typeof(T).Name,
            JsonSerializer.Serialize(message));

        return Task.CompletedTask;
    }
}