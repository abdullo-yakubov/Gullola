using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Enums;
using Xunit;

namespace FlowerShop.Tests;

public class OrderStateMachineTests
{
    [Fact]
    public void Allows_valid_gulora_order_lifecycle()
    {
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.Draft, OrderStatus.PendingPayment));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.PendingPayment, OrderStatus.Confirmed));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.Confirmed, OrderStatus.Preparing));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.Preparing, OrderStatus.QualityControl));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.QualityControl, OrderStatus.AwaitingCustomerApproval));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.AwaitingCustomerApproval, OrderStatus.ReadyForDispatch));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.ReadyForDispatch, OrderStatus.AssignedToCourier));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.AssignedToCourier, OrderStatus.InTransit));
        Assert.True(OrderStateMachine.CanTransition(OrderStatus.InTransit, OrderStatus.Delivered));
    }

    [Fact]
    public void Rejects_invalid_transitions_from_terminal_states()
    {
        Assert.False(OrderStateMachine.CanTransition(OrderStatus.Refunded, OrderStatus.Delivered));
        Assert.False(OrderStateMachine.CanTransition(OrderStatus.Delivered, OrderStatus.Draft));
        Assert.False(OrderStateMachine.CanTransition(OrderStatus.Cancelled, OrderStatus.InTransit));
    }
}
