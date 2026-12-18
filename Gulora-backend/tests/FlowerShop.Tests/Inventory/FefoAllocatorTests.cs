using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Entities;

namespace FlowerShop.Tests.Inventory;

public class FefoAllocatorTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    private static InventoryBatch Batch(int qty, int expiresInDays, bool spoiled = false, int receivedDaysAgo = 1) => new()
    {
        Sku = "ROSE-RED-60", BatchCode = Guid.NewGuid().ToString("N")[..8], QuantityAvailable = qty,
        ExpiresAtUtc = Now.AddDays(expiresInDays), ReceivedAtUtc = Now.AddDays(-receivedDaysAgo), IsSpoiled = spoiled
    };

    [Fact]
    public void Allocates_from_earliest_expiry_first()
    {
        var late = Batch(10, 9); var early = Batch(10, 2);
        var plan = FefoAllocator.Plan([late, early], 4, Now);
        Assert.True(plan.Success);
        var a = Assert.Single(plan.Allocations);
        Assert.Equal(early.Id, a.BatchId);
        Assert.Equal(4, a.Quantity);
    }

    [Fact]
    public void Spans_multiple_batches_in_expiry_order()
    {
        var b1 = Batch(3, 1); var b2 = Batch(3, 2); var b3 = Batch(3, 3);
        var plan = FefoAllocator.Plan([b3, b1, b2], 7, Now);
        Assert.True(plan.Success);
        Assert.Equal([b1.Id, b2.Id, b3.Id], plan.Allocations.Select(x => x.BatchId));
        Assert.Equal([3, 3, 1], plan.Allocations.Select(x => x.Quantity));
    }

    [Fact]
    public void Skips_expired_and_spoiled_batches()
    {
        var expired = Batch(50, -1); var spoiled = Batch(50, 5, spoiled: true); var ok = Batch(2, 5);
        var plan = FefoAllocator.Plan([expired, spoiled, ok], 3, Now);
        Assert.False(plan.Success);
        Assert.Equal(2, plan.Available);
        Assert.Empty(plan.Allocations);
    }

    [Fact]
    public void Batch_expiring_exactly_now_is_not_allocatable() =>
        Assert.False(FefoAllocator.Plan([Batch(5, 0)], 1, Now).Success);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Rejects_non_positive_quantity(int qty) =>
        Assert.False(FefoAllocator.Plan([Batch(5, 5)], qty, Now).Success);

    [Fact]
    public void Never_plans_more_than_available_and_never_negative()
    {
        var batches = new[] { Batch(2, 1), Batch(5, 2) };
        var plan = FefoAllocator.Plan(batches, 7, Now);
        Assert.True(plan.Success);
        Assert.Equal(7, plan.Allocations.Sum(a => a.Quantity));
        Assert.All(plan.Allocations, a => Assert.True(a.Quantity > 0));
        Assert.False(FefoAllocator.Plan(batches, 8, Now).Success);
    }

    [Fact]
    public void Same_expiry_prefers_older_received_batch()
    {
        var newer = Batch(5, 3, receivedDaysAgo: 1); var older = Batch(5, 3, receivedDaysAgo: 4);
        var plan = FefoAllocator.Plan([newer, older], 2, Now);
        Assert.Equal(older.Id, plan.Allocations[0].BatchId);
    }

    [Fact]
    public void Planning_does_not_mutate_batches()
    {
        var b = Batch(5, 3);
        FefoAllocator.Plan([b], 5, Now);
        Assert.Equal(5, b.QuantityAvailable);
        Assert.Equal(0, b.QuantityReserved);
    }
}
