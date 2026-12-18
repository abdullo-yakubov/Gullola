using FlowerShop.Application.Interfaces;
using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FlowerShop.Infrastructure.Services;

public class InventoryService(AppDbContext db) : IInventoryService
{
    private const int MaxConcurrencyRetries = 5;
    private static readonly StockAllocationResult Busy = new(false, "Inventory is busy, please retry.", []);

    public Task<StockAllocationResult> ReserveFefoAsync(string sku, int quantity, string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default) =>
        quantity <= 0
            ? Task.FromResult(new StockAllocationResult(false, "Quantity must be positive.", []))
            : RetryAsync(() => ReserveCoreAsync(null, sku, quantity, default, branchCode, ct), Busy);

    public Task<StockAllocationResult> ReserveForReferenceAsync(string reference, string sku, int quantity, TimeSpan ttl,
        string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return Task.FromResult(new StockAllocationResult(false, "Reference is required.", []));
        if (quantity <= 0 || ttl <= TimeSpan.Zero)
            return Task.FromResult(new StockAllocationResult(false, "Quantity and TTL must be positive.", []));
        return RetryAsync(() => ReserveCoreAsync(reference, sku, quantity, ttl, branchCode, ct), Busy);
    }

    private async Task<StockAllocationResult> ReserveCoreAsync(string? reference, string sku, int quantity, TimeSpan ttl, string branchCode, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var now = DateTime.UtcNow;

        if (reference is not null)
        {
            var existing = await db.InventoryReservations
                .Where(r => r.Reference == reference && r.Status == ReservationStatus.Active).ToListAsync(ct);
            if (existing.Count > 0) // idempotent replay
                return new StockAllocationResult(true, null, existing.Select(r => (r.BatchId, r.Quantity)).ToList());
        }

        var batches = await db.InventoryBatches
            .Where(b => b.Sku == sku && b.BranchCode == branchCode && !b.IsSpoiled && b.ExpiresAtUtc > now && b.QuantityAvailable > 0)
            .ToListAsync(ct);

        var plan = FefoAllocator.Plan(batches, quantity, now);
        if (!plan.Success)
            return new StockAllocationResult(false,
                $"Insufficient stock for SKU {sku}. Available: {plan.Available}, requested: {quantity}.", []);

        var byId = batches.ToDictionary(b => b.Id);
        foreach (var a in plan.Allocations)
        {
            var batch = byId[a.BatchId];
            batch.QuantityAvailable -= a.Quantity;
            batch.QuantityReserved += a.Quantity;
            AddMovement(batch, InventoryMovementType.Reserve, a.Quantity, reference, now: now);
            if (reference is not null)
                db.InventoryReservations.Add(new InventoryReservation
                {
                    BatchId = batch.Id, Reference = reference, Quantity = a.Quantity, CreatedAtUtc = now, ExpiresAtUtc = now + ttl
                });
        }

        await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return new StockAllocationResult(true, null, plan.Allocations.Select(a => (a.BatchId, a.Quantity)).ToList());
    }

    public Task<int> ReleaseByReferenceAsync(string reference, CancellationToken ct = default) =>
        RetryAsync(() => CloseAsync(r => r.Reference == reference || r.Reference.StartsWith(reference + ":"), ReservationStatus.Released, InventoryMovementType.Release, null, ct), 0);

    public Task<int> ConsumeByReferenceAsync(string reference, CancellationToken ct = default) =>
        RetryAsync(() => CloseAsync(r => r.Reference == reference || r.Reference.StartsWith(reference + ":"), ReservationStatus.Consumed, InventoryMovementType.Consume, null, ct), 0);

    public async Task<int> ExpireReservationsAsync(DateTime? nowUtc = null, CancellationToken ct = default)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        return await RetryAsync(() => CloseAsync(r => r.ExpiresAtUtc <= now, ReservationStatus.Expired, InventoryMovementType.Release, "Reservation expired", ct), 0, countReservations: true);
    }

    private async Task<int> CloseAsync(System.Linq.Expressions.Expression<Func<InventoryReservation, bool>> filter,
        ReservationStatus newStatus, InventoryMovementType movement, string? reason, CancellationToken ct)
    {
        await using var tx = await BeginAsync(ct);
        var reservations = await db.InventoryReservations.Where(r => r.Status == ReservationStatus.Active).Where(filter).ToListAsync(ct);
        if (reservations.Count == 0) return 0;

        var ids = reservations.Select(r => r.BatchId).Distinct().ToList();
        var batches = await db.InventoryBatches.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var now = DateTime.UtcNow;
        var units = 0;
        foreach (var r in reservations)
        {
            var batch = batches[r.BatchId];
            var qty = Math.Min(r.Quantity, batch.QuantityReserved);
            batch.QuantityReserved -= qty;
            if (newStatus != ReservationStatus.Consumed) batch.QuantityAvailable += qty;
            if (qty > 0) AddMovement(batch, movement, qty, r.Reference, reason, now);
            r.Status = newStatus;
            r.ClosedAtUtc = now;
            units += qty;
        }
        await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return units == 0 ? reservations.Count : (newStatus == ReservationStatus.Expired ? reservations.Count : units);
    }

    public Task ReleaseReservationAsync(Guid batchId, int quantity, CancellationToken ct = default) =>
        quantity <= 0 ? Task.CompletedTask : RetryAsync<int>(async () =>
        {
            await using var tx = await BeginAsync(ct);
            var batch = await db.InventoryBatches.FirstOrDefaultAsync(b => b.Id == batchId, ct);
            if (batch is null) return 0;
            var release = Math.Min(batch.QuantityReserved, quantity);
            if (release == 0) return 0;
            batch.QuantityReserved -= release;
            batch.QuantityAvailable += release;
            AddMovement(batch, InventoryMovementType.Release, release, null);
            await db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);
            return release;
        }, 0);

    public async Task<int> GetAvailableStockAsync(string sku, string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return await db.InventoryBatches
            .Where(b => b.Sku == sku && b.BranchCode == branchCode && !b.IsSpoiled && b.ExpiresAtUtc > now)
            .SumAsync(b => b.QuantityAvailable, ct);
    }

    private void AddMovement(InventoryBatch batch, InventoryMovementType type, int qty, string? reference, string? reason = null, DateTime? now = null) =>
        db.InventoryMovements.Add(new InventoryMovement
        {
            BatchId = batch.Id, Sku = batch.Sku, BranchCode = batch.BranchCode, Type = type, Quantity = qty,
            Reference = reference, Reason = reason, OccurredAtUtc = now ?? DateTime.UtcNow
        });

    /// <summary>Retries when another transaction modified the same batches (xmin mismatch).</summary>
    private async Task<T> RetryAsync<T>(Func<Task<T>> action, T onExhausted, bool countReservations = false)
    {
        if (db.Database.CurrentTransaction is not null) return await action();
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(); }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                if (attempt >= MaxConcurrencyRetries) return onExhausted;
            }
        }
    }

    // The in-memory provider used by some unit tests does not support transactions.
    private async Task<IDbContextTransaction?> BeginAsync(CancellationToken ct) =>
        db.Database.IsRelational() && db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
}
