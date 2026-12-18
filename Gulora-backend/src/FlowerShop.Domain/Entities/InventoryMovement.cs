namespace FlowerShop.Domain.Entities;

public enum InventoryMovementType
{
    Receipt = 1,
    Reserve = 2,
    Release = 3,
    Consume = 4,
    WriteOff = 5,
    Adjustment = 6
}

/// <summary>
/// Append-only inventory movement history. Rows are never updated or deleted.
/// </summary>
public class InventoryMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BatchId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string BranchCode { get; set; } = string.Empty;
    public InventoryMovementType Type { get; set; }
    /// <summary>Always positive; direction is implied by <see cref="Type"/>.</summary>
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string? Reason { get; set; }
    public Guid? ActorUserId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
