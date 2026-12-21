namespace ExpenseWallet.Application.Common.Interfaces;

public interface IEventPublisher
{
    Task PublishAsync<T>(string topicOrQueueName, T message, CancellationToken ct = default);
}