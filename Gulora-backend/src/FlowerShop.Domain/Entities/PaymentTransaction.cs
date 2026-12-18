namespace FlowerShop.Domain.Entities;

/// <summary>
/// Auditable payment transaction record with idempotency and refund tracking.
/// </summary>
public class PaymentTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Provider { get; set; } = "CashOnDelivery"; // CashOnDelivery, Alif, DushanbeCity, SmartPay, Card
    public string ProviderMode { get; set; } = "Sandbox"; // Live, Sandbox, Simulated
    public string? ExternalTransactionId { get; set; }
    public decimal AmountTjs { get; set; }
    public decimal RefundedAmountTjs { get; set; }
    public string Currency { get; set; } = "TJS";
    public string Status { get; set; } = "Pending"; // Pending, Authorized, Captured, Failed, PartiallyRefunded, Refunded
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
