using FlowerShop.API.Security;
using FlowerShop.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.API.Controllers;

[ApiController]
[Route("api/v1/inventory")]
public class InventoryController(IInventoryService inventory) : ControllerBase
{
    public record ReserveRequest(string Sku, int Quantity, string BranchCode = "DUSHANBE-MAIN");

    [HttpGet("stock/{sku}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetStock(string sku, [FromQuery] string branchCode = "DUSHANBE-MAIN", CancellationToken ct = default)
    {
        var available = await inventory.GetAvailableStockAsync(sku, branchCode, ct);
        return Ok(new { success = true, data = new { sku, branchCode, available } });
    }

    [HttpPost("reserve")]
    [Authorize(Policy = AuthorizationPolicies.StorekeeperAccess)]
    public async Task<IActionResult> Reserve([FromBody] ReserveRequest req, CancellationToken ct)
    {
        var result = await inventory.ReserveFefoAsync(req.Sku, req.Quantity, req.BranchCode, ct);
        if (!result.Success)
            return Conflict(new { success = false, error = new { code = "CONFLICT", message = result.ErrorMessage } });

        return Ok(new { success = true, data = result.Allocations });
    }
}
