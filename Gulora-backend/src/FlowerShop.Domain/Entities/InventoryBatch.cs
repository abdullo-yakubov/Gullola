namespace FlowerShop.Domain.Entities;

/// <summary>
/// Warehouse flower/material batch supporting FEFO (First-Expired, First-Out) allocation.
/// Concurrency is guarded by the PostgreSQL <c>xmin</c> system column (see configuration).
/// </summary>
public class InventoryBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = string.Empty;
    public string BatchCode { get; set; } = string.Empty;
    public string NameRu { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameTg { get; set; } = string.Empty;
    public string BranchCode { get; set; } = "DUSHANBE-MAIN";
    public int QuantityAvailable { get; set; }
    public int QuantityReserved { get; set; }
    public decimal UnitCostTjs { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public bool IsSpoiled { get; set; }
    public uint RowVersion { get; set; }

    public bool IsAllocatable(DateTime nowUtc) =>
        !IsSpoiled && ExpiresAtUtc > nowUtc && QuantityAvailable > 0;
}
