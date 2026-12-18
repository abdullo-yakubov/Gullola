using FlowerShop.Domain.Enums;

namespace FlowerShop.Domain.Constants;

/// <summary>
/// Explicit order state machine enforcing valid GULORA lifecycle transitions.
/// </summary>
public static class OrderStateMachine
{
    private static readonly Dictionary<OrderStatus, HashSet<OrderStatus>> AllowedTransitions = new()
    {
        [OrderStatus.Draft] = new() { OrderStatus.PendingPayment, OrderStatus.Confirmed, OrderStatus.Cancelled },
        [OrderStatus.PendingPayment] = new() { OrderStatus.Confirmed, OrderStatus.Cancelled },
        [OrderStatus.Confirmed] = new() { OrderStatus.Preparing, OrderStatus.Cancelled, OrderStatus.RefundPending },
        [OrderStatus.Preparing] = new() { OrderStatus.QualityControl, OrderStatus.AwaitingCustomerApproval, OrderStatus.Cancelled, OrderStatus.RefundPending },
        [OrderStatus.QualityControl] = new() { OrderStatus.AwaitingCustomerApproval, OrderStatus.ReadyForDispatch, OrderStatus.Preparing },
        [OrderStatus.AwaitingCustomerApproval] = new() { OrderStatus.ReadyForDispatch, OrderStatus.Preparing, OrderStatus.Cancelled, OrderStatus.RefundPending },
        [OrderStatus.ReadyForDispatch] = new() { OrderStatus.AssignedToCourier, OrderStatus.Cancelled },
        [OrderStatus.AssignedToCourier] = new() { OrderStatus.InTransit, OrderStatus.ReadyForDispatch, OrderStatus.DeliveryFailed },
        [OrderStatus.InTransit] = new() { OrderStatus.Delivered, OrderStatus.DeliveryFailed },
        [OrderStatus.DeliveryFailed] = new() { OrderStatus.AssignedToCourier, OrderStatus.Cancelled, OrderStatus.RefundPending },
        [OrderStatus.Delivered] = new() { OrderStatus.RefundPending, OrderStatus.PartiallyRefunded },
        [OrderStatus.RefundPending] = new() { OrderStatus.PartiallyRefunded, OrderStatus.Refunded },
        [OrderStatus.PartiallyRefunded] = new() { OrderStatus.Refunded },
        [OrderStatus.Refunded] = new(),
        [OrderStatus.Cancelled] = new() { OrderStatus.RefundPending, OrderStatus.Refunded }
    };

    /// <summary>Legacy/alias statuses collapse to the canonical lifecycle state.</summary>
    public static OrderStatus Canonical(OrderStatus s) => s switch
    {
        OrderStatus.Accepted => OrderStatus.Confirmed,
        OrderStatus.Assembling => OrderStatus.Preparing,
        OrderStatus.PhotoReady => OrderStatus.AwaitingCustomerApproval,
        OrderStatus.CourierEnRoute => OrderStatus.InTransit,
        _ => s
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to)
    {
        from = Canonical(from); to = Canonical(to);
        return from == to || (AllowedTransitions.TryGetValue(from, out var allowed) && allowed.Contains(to));
    }

    public static IReadOnlyCollection<OrderStatus> GetAllowedNextStates(OrderStatus current)
        => AllowedTransitions.TryGetValue(Canonical(current), out var allowed) ? allowed : Array.Empty<OrderStatus>();
}
