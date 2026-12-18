using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Tests.Inventory;

[Trait("Category", "PostgresIntegration")]
public class InventoryPostgresTests
{
    private static AppDbContext NewDb() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(Environment.GetEnvironmentVariable(PostgresFactAttribute.EnvVar)).Options);

    private static async Task<string> SeedAsync(params (int qty, int days)[] batches)
    {
        var sku = "T-" + Guid.NewGuid().ToString("N")[..10];
        await using var db = NewDb();
        var i = 0;
        foreach (var (qty, days) in batches)
            db.InventoryBatches.Add(new InventoryBatch
            {
                Sku = sku, BatchCode = $"B{i++}", QuantityAvailable = qty, ExpiresAtUtc = DateTime.UtcNow.AddDays(days)
            });
        await db.SaveChangesAsync();
        return sku;
    }

    [PostgresFact]
    public async Task Two_customers_racing_for_last_flower_only_one_wins()
    {
        var sku = await SeedAsync((1, 3));
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var db = NewDb();
            return await new InventoryService(db).ReserveFefoAsync(sku, 1);
        }));

        Assert.Equal(1, results.Count(r => r.Success));
        await using var check = NewDb();
        var batch = await check.InventoryBatches.SingleAsync(b => b.Sku == sku);
        Assert.Equal(0, batch.QuantityAvailable);
        Assert.Equal(1, batch.QuantityReserved);
        Assert.Equal(1, await check.InventoryMovements.CountAsync(m => m.Sku == sku));
    }

    [PostgresFact]
    public async Task Concurrent_reservations_never_oversell_and_conserve_total()
    {
        var sku = await SeedAsync((10, 1), (10, 5));
        var results = await Task.WhenAll(Enumerable.Range(0, 15).Select(async _ =>
        {
            await using var db = NewDb();
            return await new InventoryService(db).ReserveFefoAsync(sku, 2);
        }));

        var reserved = results.Where(r => r.Success).Sum(r => r.Allocations.Sum(a => a.Quantity));
        await using var check = NewDb();
        var batches = await check.InventoryBatches.Where(b => b.Sku == sku).ToListAsync();
        Assert.True(reserved <= 20);
        Assert.Equal(reserved, batches.Sum(b => b.QuantityReserved));
        Assert.Equal(20, batches.Sum(b => b.QuantityAvailable + b.QuantityReserved));
        Assert.All(batches, b => Assert.True(b.QuantityAvailable >= 0));
    }

    [PostgresFact]
    public async Task Release_returns_stock_and_writes_movement()
    {
        var sku = await SeedAsync((5, 3));
        await using var db = NewDb();
        var svc = new InventoryService(db);
        var res = await svc.ReserveFefoAsync(sku, 3);
        Assert.True(res.Success);
        await svc.ReleaseReservationAsync(res.Allocations[0].BatchId, 3);

        await using var check = NewDb();
        Assert.Equal(5, await new InventoryService(check).GetAvailableStockAsync(sku));
        Assert.Equal(2, await check.InventoryMovements.CountAsync(m => m.Sku == sku));
    }

    [PostgresFact]
    public async Task Database_rejects_negative_stock()
    {
        var sku = await SeedAsync((1, 3));
        await using var db = NewDb();
        var batch = await db.InventoryBatches.SingleAsync(b => b.Sku == sku);
        batch.QuantityAvailable = -1;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
