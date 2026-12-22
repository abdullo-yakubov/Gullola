using System.Security.Claims;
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
        var userId = CurrentUserId;
        var designs = await db.CustomBouquetDesigns
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Take(20)
            .ToListAsync(ct);
        return Ok(new { success = true, data = designs });
    }

    // Anonymous visitors may save a draft; a signed-in user's designs are linked to the account.
    private Guid? CurrentUserId =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static string? Validate(SaveDesignRequest req)
    {
        if (req.Title is { Length: > 200 }) return "Название слишком длинное";
        if (req.CompositionJson is null || req.CompositionJson.Length > 20_000) return "Состав слишком большой";
        try { using var _ = System.Text.Json.JsonDocument.Parse(req.CompositionJson); }
        catch (System.Text.Json.JsonException) { return "Состав должен быть корректным JSON"; }
        if (req.PackagingCode is null || req.PackagingCode.Length > 64) return "Некорректная упаковка";
        if (req.RibbonColor is null || req.RibbonColor.Length > 64) return "Некорректный цвет ленты";
        if (req.GreetingMessage is { Length: > 1000 }) return "Поздравление слишком длинное";
        if (req.EstimatedPriceTjs is < 0 or > 1_000_000) return "Некорректная цена";
        return null;
    }

    [HttpPost("designs")]
    [AllowAnonymous]
    public async Task<IActionResult> SaveDesign([FromBody] SaveDesignRequest req, CancellationToken ct)
    {
        if (Validate(req) is { } error)
            return BadRequest(FlowerShop.Application.DTOs.Common.ApiResponse<object>.Fail("VALIDATION_ERROR", error));
        var design = new CustomBouquetDesign
        {
            UserId = CurrentUserId,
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
