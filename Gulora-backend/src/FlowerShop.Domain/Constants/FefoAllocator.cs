using FlowerShop.Domain.Entities;

namespace FlowerShop.Domain.Constants;

public sealed record FefoAllocation(Guid BatchId, int Quantity);

public sealed record FefoPlan(bool Success, int Available, IReadOnlyList<FefoAllocation> Allocations);

/// <summary>
/// Pure First-Expired-First-Out planner. Does not mutate batches; callers apply the plan transactionally.
/// </summary>
public static class FefoAllocator
{
    public static FefoPlan Plan(IEnumerable<InventoryBatch> batches, int quantity, DateTime nowUtc)
    {
        var candidates = batches
            .Where(b => b.IsAllocatable(nowUtc))
            .OrderBy(b => b.ExpiresAtUtc)
            .ThenBy(b => b.ReceivedAtUtc)
            .ThenBy(b => b.Id)
            .ToList();

        var available = candidates.Sum(b => b.QuantityAvailable);
        if (quantity <= 0 || available < quantity)
            return new FefoPlan(false, available, []);

        var remaining = quantity;
        var allocations = new List<FefoAllocation>();
        foreach (var batch in candidates)
        {
            if (remaining == 0) break;
            var take = Math.Min(batch.QuantityAvailable, remaining);
            allocations.Add(new FefoAllocation(batch.Id, take));
            remaining -= take;
        }
        return new FefoPlan(true, available, allocations);
    }
}
