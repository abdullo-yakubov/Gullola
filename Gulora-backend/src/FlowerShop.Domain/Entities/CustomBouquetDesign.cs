namespace FlowerShop.Domain.Entities;

/// <summary>
/// Saved custom bouquet configuration created in GULORA Bouquet Studio 2D.
/// </summary>
public class CustomBouquetDesign
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string Title { get; set; } = "My GULORA Bouquet";
    public string CompositionJson { get; set; } = "[]";
    public string PackagingCode { get; set; } = "kraft";
    public string RibbonColor { get; set; } = "champagne_gold";
    public string? GreetingMessage { get; set; }
    public decimal EstimatedPriceTjs { get; set; }
    public int EstimatedAssemblyMinutes { get; set; } = 25;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
