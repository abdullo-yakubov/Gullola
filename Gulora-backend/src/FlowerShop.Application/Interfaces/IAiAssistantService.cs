namespace FlowerShop.Application.Interfaces;

/// <summary>
/// Provider-independent GULORA AI assistant with deterministic fallback.
/// </summary>
public interface IAiAssistantService
{
    Task<string> GenerateGreetingMessageAsync(string occasion, string recipient, string language = "ru", CancellationToken ct = default);
}
