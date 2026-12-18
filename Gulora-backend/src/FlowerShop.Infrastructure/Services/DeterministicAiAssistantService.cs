using FlowerShop.Application.Interfaces;

namespace FlowerShop.Infrastructure.Services;

/// <summary>
/// Deterministic fallback AI assistant for greeting messages when external LLM providers are not configured.
/// </summary>
public class DeterministicAiAssistantService : IAiAssistantService
{
    public Task<string> GenerateGreetingMessageAsync(string occasion, string recipient, string language = "ru", CancellationToken ct = default)
    {
        var target = string.IsNullOrWhiteSpace(recipient) ? (language == "en" ? "Dear" : "Дорогой человек") : recipient.Trim();
        var result = language.ToLowerInvariant() switch
        {
            "en" => $"Happy {occasion}, {target}! May these flowers from GULORA bring warmth, joy, and unforgettable emotions.",
            "tg" => $"{target} азиз! Бо ин гулҳои зебои GULORA ба шумо шодӣ, муҳаббат ва лаҳзаҳои фаромӯшнашаванда таманно дорем!",
            _ => $"{target}, с прекрасным поводом ({occasion})! Пусть эти цветы от GULORA подарят тепло, радость и искренние эмоции."
        };
        return Task.FromResult(result);
    }
}
