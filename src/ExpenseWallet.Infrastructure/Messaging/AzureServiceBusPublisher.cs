using System.Text.Json;
using Azure.Messaging.ServiceBus;
using ExpenseWallet.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;

namespace ExpenseWallet.Infrastructure.Messaging;

public class AzureServiceBusPublisher : IEventPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client;

    public AzureServiceBusPublisher(IConfiguration configuration)
    {
        var connectionString = configuration["ServiceBus:ConnectionString"]
            ?? throw new InvalidOperationException("ServiceBus:ConnectionString is not configured.");
        _client = new ServiceBusClient(connectionString);
    }

    public async Task PublishAsync<T>(string topicOrQueueName, T message, CancellationToken ct = default)
    {
        await using var sender = _client.CreateSender(topicOrQueueName);
        var json = JsonSerializer.Serialize(message);
        var busMessage = new ServiceBusMessage(json)
        {
            ContentType = "application/json",
            Subject = typeof(T).Name
        };

        await sender.SendMessageAsync(busMessage, ct);
    }

    public ValueTask DisposeAsync() => _client.DisposeAsync();
}