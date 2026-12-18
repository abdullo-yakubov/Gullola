namespace FlowerShop.Application.Interfaces;

/// <summary>
/// Publishes domain events into the transactional outbox within the current DbContext transaction.
/// </summary>
public interface IOutboxPublisher
{
    Task PublishAsync<TPayload>(string eventType, TPayload payload, string? correlationId = null, CancellationToken ct = default);
}
