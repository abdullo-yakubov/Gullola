using FlowerShop.Application.Interfaces;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlowerShop.Tests.Inventory;

[Trait("Category", "PostgresIntegration")]
public class OutboxDispatcherTests
{
    private sealed class Handler(string type, Func<Task> action) : IOutboxHandler
    {
        public string EventType => type;
        public int Calls;
        public Task HandleAsync(string payloadJson, string? correlationId, CancellationToken ct) { Calls++; return action(); }
    }

    private static AppDbContext Db() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(Environment.GetEnvironmentVariable(PostgresFactAttribute.EnvVar)).Options);

    private static async Task<OutboxMessage> AddMsg(AppDbContext db, string type)
    {
        var m = new OutboxMessage { EventType = type, PayloadJson = "{}", NextAttemptAtUtc = DateTime.UtcNow.AddMinutes(-1) };
        db.OutboxMessages.Add(m); await db.SaveChangesAsync(); return m;
    }

    [PostgresFact]
    public async Task Success_marks_processed()
    {
        using var db = Db(); var t = "t." + Guid.NewGuid(); var m = await AddMsg(db, t);
        var h = new Handler(t, () => Task.CompletedTask);
        Assert.Equal(1, await new OutboxDispatcher(db, [h], NullLogger<OutboxDispatcher>.Instance).DispatchBatchAsync());
        Assert.NotNull(m.ProcessedAtUtc);
        Assert.Equal(0, await new OutboxDispatcher(db, [h], NullLogger<OutboxDispatcher>.Instance).DispatchBatchAsync());
        Assert.Equal(1, h.Calls);
    }

    [PostgresFact]
    public async Task Failure_backs_off_then_dead_letters()
    {
        using var db = Db(); var t = "t." + Guid.NewGuid(); var m = await AddMsg(db, t);
        var d = new OutboxDispatcher(db, [new Handler(t, () => throw new InvalidOperationException("boom"))], NullLogger<OutboxDispatcher>.Instance);
        var now = DateTime.UtcNow;
        await d.DispatchBatchAsync(nowUtc: now);
        Assert.Equal(1, m.RetryCount);
        Assert.True(m.NextAttemptAtUtc > now);
        Assert.False(m.IsDeadLetter);
        for (var i = 0; i < OutboxDispatcher.MaxAttempts; i++)
        {
            now = m.NextAttemptAtUtc.AddSeconds(1);
            await d.DispatchBatchAsync(nowUtc: now);
        }
        Assert.True(m.IsDeadLetter);
        Assert.Null(m.ProcessedAtUtc);
    }

    [Fact]
    public void Backoff_grows_and_is_capped()
    {
        Assert.True(OutboxDispatcher.Backoff(2) > OutboxDispatcher.Backoff(1));
        Assert.Equal(TimeSpan.FromHours(1), OutboxDispatcher.Backoff(50));
    }
}

[Trait("Category", "PostgresIntegration")]
public class ReservationPostgresTests
{
    private static AppDbContext NewDb() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(Environment.GetEnvironmentVariable(PostgresFactAttribute.EnvVar)).Options);

    private static async Task<string> Seed(int qty)
    {
        var sku = "R-" + Guid.NewGuid().ToString("N")[..10];
        await using var db = NewDb();
        db.InventoryBatches.Add(new InventoryBatch { Sku = sku, BatchCode = "B", QuantityAvailable = qty, ExpiresAtUtc = DateTime.UtcNow.AddDays(3) });
        await db.SaveChangesAsync();
        return sku;
    }

    [PostgresFact]
    public async Task Reserve_by_reference_is_idempotent()
    {
        var sku = await Seed(5); var r = "order-" + Guid.NewGuid();
        await using var db = NewDb();
        var s = new InventoryService(db);
        Assert.True((await s.ReserveForReferenceAsync(r, sku, 3, TimeSpan.FromMinutes(10))).Success);
        Assert.True((await s.ReserveForReferenceAsync(r, sku, 3, TimeSpan.FromMinutes(10))).Success);
        await using var c = NewDb();
        Assert.Equal(3, (await c.InventoryBatches.SingleAsync(b => b.Sku == sku)).QuantityReserved);
    }

    [PostgresFact]
    public async Task Release_returns_stock_and_consume_does_not()
    {
        var sku = await Seed(5); var a = "a-" + Guid.NewGuid(); var b = "b-" + Guid.NewGuid();
        await using var db = NewDb(); var s = new InventoryService(db);
        await s.ReserveForReferenceAsync(a, sku, 2, TimeSpan.FromMinutes(10));
        await s.ReserveForReferenceAsync(b, sku, 2, TimeSpan.FromMinutes(10));
        await s.ReleaseByReferenceAsync(a);
        await s.ConsumeByReferenceAsync(b);
        await using var c = NewDb();
        var batch = await c.InventoryBatches.SingleAsync(x => x.Sku == sku);
        Assert.Equal(3, batch.QuantityAvailable);
        Assert.Equal(0, batch.QuantityReserved);
        Assert.Equal(0, await s.ReleaseByReferenceAsync(a)); // already closed
    }

    [PostgresFact]
    public async Task Expired_reservations_return_stock()
    {
        var sku = await Seed(4); var r = "e-" + Guid.NewGuid();
        await using var db = NewDb(); var s = new InventoryService(db);
        await s.ReserveForReferenceAsync(r, sku, 4, TimeSpan.FromMinutes(1));
        await s.ExpireReservationsAsync(DateTime.UtcNow.AddMinutes(5));
        await using var c = NewDb();
        Assert.Equal(4, (await c.InventoryBatches.SingleAsync(x => x.Sku == sku)).QuantityAvailable);
    }
}
