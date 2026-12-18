using System.Security.Claims;
using FlowerShop.API.Security;
using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Enums;
using FlowerShop.Infrastructure.Persistence;
using FlowerShop.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.API.Controllers;

public record ChangeOrderStatusRequest(string Status, string? Note);

[ApiController]
[Route("api/v1/staff/orders")]
[Authorize]
public class StaffOrdersController(AppDbContext db, OrderWorkflowService workflow) : ControllerBase
{
    private Guid ActorId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, [FromQuery] int limit = 50, CancellationToken ct = default)
    {
        if (!AuthorizationPolicies.HasPermission(User, Permissions.OrdersViewAll)
            && !AuthorizationPolicies.HasPermission(User, Permissions.OrdersPrepare)
            && !AuthorizationPolicies.HasPermission(User, Permissions.OrdersDeliver))
            return Forbid();

        var q = db.Orders.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status.Replace("_", ""), true, out var s))
            q = q.Where(o => o.Status == s);
        var rows = await q.OrderByDescending(o => o.CreatedAt).Take(Math.Clamp(limit, 1, 200))
            .Select(o => new { o.Id, o.OrderNumber, o.Status, o.Total, o.CustomerName, o.Address, o.DeliveryDate, o.DeliveryTime, o.CreatedAt })
            .ToListAsync(ct);
        return Ok(new
        {
            success = true,
            data = rows.Select(o => new
            {
                o.Id, o.OrderNumber, status = o.Status.ToApiString(), o.Total, o.CustomerName, o.Address,
                o.DeliveryDate, o.DeliveryTime, o.CreatedAt,
                allowedNext = OrderStateMachine.GetAllowedNextStates(o.Status).Select(x => x.ToApiString())
            })
        });
    }

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeOrderStatusRequest req, CancellationToken ct)
    {
        if (!Enum.TryParse<OrderStatus>(req.Status.Replace("_", ""), true, out var to) || !Enum.IsDefined(to))
            return BadRequest(new { success = false, error = new { code = "VALIDATION_ERROR", message = "Неизвестный статус" } });
        if (!AuthorizationPolicies.HasPermission(User, OrderWorkflowService.RequiredPermission(to)))
            return Forbid();
        var result = await workflow.TransitionAsync(id, to, ActorId, req.Note, ct);
        return Ok(new { success = true, data = new { status = result.ToApiString() } });
    }
}
