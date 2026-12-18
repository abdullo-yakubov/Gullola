namespace FlowerShop.Application.Interfaces;

public record PaymentIntentRequest(Guid OrderId, decimal AmountTjs, string Provider, string IdempotencyKey);
public record PaymentIntentResult(bool Success, string ProviderMode, string? ExternalTransactionId, string Status, string? ErrorMessage);

/// <summary>
/// Provider-independent payment gateway abstraction.
/// </summary>
public interface IPaymentGateway
{
    string ProviderName { get; }
    string ProviderMode { get; } // Live, Sandbox, Simulated, Unavailable
    Task<PaymentIntentResult> CreatePaymentAsync(PaymentIntentRequest request, CancellationToken ct = default);
    Task<PaymentIntentResult> RefundAsync(string externalTransactionId, decimal amountTjs, string idempotencyKey, CancellationToken ct = default);
}
