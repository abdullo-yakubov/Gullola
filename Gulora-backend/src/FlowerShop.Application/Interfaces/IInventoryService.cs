namespace FlowerShop.Application.Interfaces;

public record StockAllocationResult(bool Success, string? ErrorMessage, IReadOnlyList<(Guid BatchId, int Quantity)> Allocations);

/// <summary>
/// Transactional inventory and FEFO (First-Expired, First-Out) allocation service.
/// </summary>
public interface IInventoryService
{
    Task<StockAllocationResult> ReserveFefoAsync(string sku, int quantity, string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default);

    /// <summary>
    /// Idempotent per <paramref name="reference"/>: repeating the call returns the existing active reservation.
    /// The reservation expires after <paramref name="ttl"/> unless consumed.
    /// </summary>
    Task<StockAllocationResult> ReserveForReferenceAsync(string reference, string sku, int quantity, TimeSpan ttl,
        string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default);

    /// <summary>Returns stock of all active reservations of the reference. Returns number of units released.</summary>
    Task<int> ReleaseByReferenceAsync(string reference, CancellationToken ct = default);

    /// <summary>Permanently consumes active reservations (order fulfilled). Returns number of units consumed.</summary>
    Task<int> ConsumeByReferenceAsync(string reference, CancellationToken ct = default);

    /// <summary>Releases reservations past their expiry. Returns number of reservations expired.</summary>
    Task<int> ExpireReservationsAsync(DateTime? nowUtc = null, CancellationToken ct = default);

    Task ReleaseReservationAsync(Guid batchId, int quantity, CancellationToken ct = default);
    Task<int> GetAvailableStockAsync(string sku, string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default);
}
