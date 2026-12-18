namespace FlowerShop.Domain.Entities;

public enum ReservationStatus { Active = 1, Released = 2, Consumed = 3, Expired = 4 }

/// <summary>Reservation of a quantity from one batch, tied to a business reference (e.g. order number).</summary>
public class InventoryReservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BatchId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
}
