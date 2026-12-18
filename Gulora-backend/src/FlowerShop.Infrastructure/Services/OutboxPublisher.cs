using System.Text.Json;
using FlowerShop.Application.Interfaces;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;

namespace FlowerShop.Infrastructure.Services;

public class OutboxPublisher(AppDbContext db) : IOutboxPublisher
{
    public async Task PublishAsync<TPayload>(string eventType, TPayload payload, string? correlationId = null, CancellationToken ct = default)
    {
        var message = new OutboxMessage
        {
            EventType = eventType,
            PayloadJson = JsonSerializer.Serialize(payload),
            CorrelationId = correlationId,
            OccurredAtUtc = DateTime.UtcNow
        };
        await db.OutboxMessages.AddAsync(message, ct);
    }
}
