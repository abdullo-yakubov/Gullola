using FlowerShop.Application.Interfaces;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlowerShop.Infrastructure.Services;

/// <summary>
/// At-least-once outbox delivery: exponential backoff via NextAttemptAtUtc, dead-letter after MaxAttempts.
/// Handlers must be idempotent.
/// </summary>
public class OutboxDispatcher(AppDbContext db, IEnumerable<IOutboxHandler> handlers, ILogger<OutboxDispatcher> logger)
{
    public const int MaxAttempts = 8;
    private readonly ILookup<string, IOutboxHandler> _handlers = handlers.ToLookup(h => h.EventType);

    public static TimeSpan Backoff(int retryCount) =>
        TimeSpan.FromSeconds(Math.Min(Math.Pow(2, retryCount) * 5, 3600));

    public async Task<int> DispatchBatchAsync(int batchSize = 50, DateTime? nowUtc = null, CancellationToken ct = default)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var messages = await db.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && !m.IsDeadLetter && m.NextAttemptAtUtc <= now)
            .OrderBy(m => m.NextAttemptAtUtc).Take(batchSize).ToListAsync(ct);

        foreach (var m in messages)
        {
            try
            {
                foreach (var h in _handlers[m.EventType])
                    await h.HandleAsync(m.PayloadJson, m.CorrelationId, ct);
                m.ProcessedAtUtc = now;
                m.LastError = null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                m.RetryCount++;
                m.LastError = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
                if (m.RetryCount >= MaxAttempts) m.IsDeadLetter = true;
                else m.NextAttemptAtUtc = now + Backoff(m.RetryCount);
                logger.LogWarning(ex, "Outbox message {Id} ({Type}) failed, attempt {Attempt}", m.Id, m.EventType, m.RetryCount);
            }
        }
        await db.SaveChangesAsync(ct);
        return messages.Count(m => m.ProcessedAtUtc != null);
    }
}
