using FlowerShop.Application.Interfaces;

namespace FlowerShop.Infrastructure.Services;

/// <summary>
/// Explicit Sandbox payment gateway for local development and testing when live provider credentials are unavailable.
/// </summary>
public class SandboxPaymentGateway : IPaymentGateway
{
    public string ProviderName => "GULORA-Sandbox";
    public string ProviderMode => "Sandbox";

    public Task<PaymentIntentResult> CreatePaymentAsync(PaymentIntentRequest request, CancellationToken ct = default)
    {
        if (request.AmountTjs <= 0)
            return Task.FromResult(new PaymentIntentResult(false, ProviderMode, null, "Failed", "Amount must be positive."));

        var txId = $"sbx_{request.IdempotencyKey[..Math.Min(12, request.IdempotencyKey.Length)]}";
        return Task.FromResult(new PaymentIntentResult(true, ProviderMode, txId, "Captured", null));
    }

    public Task<PaymentIntentResult> RefundAsync(string externalTransactionId, decimal amountTjs, string idempotencyKey, CancellationToken ct = default)
    {
        if (amountTjs <= 0)
            return Task.FromResult(new PaymentIntentResult(false, ProviderMode, externalTransactionId, "Failed", "Refund amount must be positive."));

        return Task.FromResult(new PaymentIntentResult(true, ProviderMode, externalTransactionId, "Refunded", null));
    }
}
