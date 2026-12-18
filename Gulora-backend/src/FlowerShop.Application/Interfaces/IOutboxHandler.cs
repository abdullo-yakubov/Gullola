namespace FlowerShop.Application.Interfaces;

/// <summary>Consumer of outbox events. Handlers must be idempotent: delivery is at-least-once.</summary>
public interface IOutboxHandler
{
    string EventType { get; }
    Task HandleAsync(string payloadJson, string? correlationId, CancellationToken ct);
}
