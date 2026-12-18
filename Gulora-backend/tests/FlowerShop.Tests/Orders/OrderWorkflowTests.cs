using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Enums;
using FlowerShop.Infrastructure.Services;

namespace FlowerShop.Tests.Orders;

public class OrderWorkflowTests
{
    [Theory]
    [InlineData(OrderStatus.Accepted, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Accepted, OrderStatus.Assembling)]
    [InlineData(OrderStatus.Preparing, OrderStatus.QualityControl)]
    [InlineData(OrderStatus.QualityControl, OrderStatus.ReadyForDispatch)]
    [InlineData(OrderStatus.ReadyForDispatch, OrderStatus.AssignedToCourier)]
    [InlineData(OrderStatus.AssignedToCourier, OrderStatus.CourierEnRoute)]
    [InlineData(OrderStatus.InTransit, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Accepted, OrderStatus.Cancelled)]
    public void Valid_transitions_are_allowed(OrderStatus from, OrderStatus to) =>
        Assert.True(OrderStateMachine.CanTransition(from, to));

    [Theory]
    [InlineData(OrderStatus.Accepted, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Refunded, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Preparing, OrderStatus.InTransit)]
    public void Invalid_transitions_are_rejected(OrderStatus from, OrderStatus to) =>
        Assert.False(OrderStateMachine.CanTransition(from, to));

    [Theory]
    [InlineData(OrderStatus.Preparing, Permissions.OrdersPrepare)]
    [InlineData(OrderStatus.ReadyForDispatch, Permissions.OrdersPrepare)]
    [InlineData(OrderStatus.Delivered, Permissions.OrdersDeliver)]
    [InlineData(OrderStatus.Cancelled, Permissions.OrdersViewAll)]
    public void Each_target_status_maps_to_a_permission(OrderStatus to, string permission) =>
        Assert.Equal(permission, OrderWorkflowService.RequiredPermission(to));

    [Fact]
    public void Courier_cannot_prepare_and_florist_cannot_deliver()
    {
        Assert.False(RolePermissions.Has(UserRole.Courier, Permissions.OrdersPrepare));
        Assert.False(RolePermissions.Has(UserRole.Florist, Permissions.OrdersDeliver));
        Assert.True(RolePermissions.Has(UserRole.Florist, Permissions.OrdersPrepare));
        Assert.True(RolePermissions.Has(UserRole.Courier, Permissions.OrdersDeliver));
    }
}
