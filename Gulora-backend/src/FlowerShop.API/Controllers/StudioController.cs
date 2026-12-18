using FlowerShop.API.Security;
using FlowerShop.Domain.Entities;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.API.Controllers;

[ApiController]
[Route("api/v1/studio")]
public class StudioController(AppDbContext db) : ControllerBase
{
    public record SaveDesignRequest(
        string Title,
        string CompositionJson,
        string PackagingCode,
        string RibbonColor,
        string? GreetingMessage,
        decimal EstimatedPriceTjs,
        int EstimatedAssemblyMinutes);

    [HttpGet("designs")]
    [Authorize]
    public async Task<IActionResult> GetMyDesigns(CancellationToken ct)
    {
        var designs = await db.CustomBouquetDesigns
            .OrderByDescending(d => d.CreatedAtUtc)
            .Take(20)
            .ToListAsync(ct);
        return Ok(new { success = true, data = designs });
    }

    [HttpPost("designs")]
    [AllowAnonymous]
    public async Task<IActionResult> SaveDesign([FromBody] SaveDesignRequest req, CancellationToken ct)
    {
        var design = new CustomBouquetDesign
        {
            Title = string.IsNullOrWhiteSpace(req.Title) ? "My GULORA Bouquet" : req.Title.Trim(),
            CompositionJson = req.CompositionJson,
            PackagingCode = req.PackagingCode,
            RibbonColor = req.RibbonColor,
            GreetingMessage = req.GreetingMessage,
            EstimatedPriceTjs = req.EstimatedPriceTjs,
            EstimatedAssemblyMinutes = Math.Max(15, req.EstimatedAssemblyMinutes)
        };
        await db.CustomBouquetDesigns.AddAsync(design, ct);
        await db.SaveChangesAsync(ct);
        return Ok(new { success = true, data = design });
    }
}
