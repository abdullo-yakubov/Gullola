using FlowerShop.Application.Interfaces;
using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Entities;
using FlowerShop.Domain.Enums;
using FlowerShop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowerShop.Infrastructure.Services;

/// <summary>Staff-side order lifecycle: validates transitions, applies stock effects, writes history and outbox events.</summary>
public class OrderWorkflowService(AppDbContext db, IInventoryService inventory, IOutboxPublisher outbox)
{
    /// <summary>The permission a staff member needs to move an order into <paramref name="to"/>.</summary>
    public static string RequiredPermission(OrderStatus to) => OrderStateMachine.Canonical(to) switch
    {
        OrderStatus.Preparing or OrderStatus.QualityControl or OrderStatus.AwaitingCustomerApproval
            or OrderStatus.ReadyForDispatch => Permissions.OrdersPrepare,
        OrderStatus.AssignedToCourier or OrderStatus.InTransit or OrderStatus.Delivered
            or OrderStatus.DeliveryFailed => Permissions.OrdersDeliver,
        _ => Permissions.OrdersViewAll
    };

    public async Task<OrderStatus> TransitionAsync(Guid orderId, OrderStatus to, Guid actorId, string? note, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new AppException("NOT_FOUND", "Заказ не найден");

        var from = order.Status;
        if (OrderStateMachine.Canonical(from) == OrderStateMachine.Canonical(to))
            return from; // idempotent repeat
        if (!OrderStateMachine.CanTransition(from, to))
            throw new AppException("CONFLICT", $"Переход {from.ToApiString()} → {to.ToApiString()} недопустим");

        var now = DateTimeOffset.UtcNow;
        order.Status = to;
        order.UpdatedAt = now;
        var canonical = OrderStateMachine.Canonical(to);
        if (canonical != OrderStatus.Confirmed) order.IsCancellable = false;
        if (canonical == OrderStatus.Cancelled) order.CancelReason = note;

        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id, FromStatus = from, ToStatus = to, ChangedBy = actorId, Note = note, CreatedAt = now
        });

        var reference = $"order:{order.Id}";
        if (canonical == OrderStatus.Preparing) await inventory.ConsumeByReferenceAsync(reference, ct);
        else if (canonical is OrderStatus.Cancelled) await inventory.ReleaseByReferenceAsync(reference, ct);

        await outbox.PublishAsync("order.status_changed",
            new { orderId = order.Id, order.OrderNumber, from = from.ToApiString(), to = to.ToApiString() }, order.OrderNumber, ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return to;
    }
}
