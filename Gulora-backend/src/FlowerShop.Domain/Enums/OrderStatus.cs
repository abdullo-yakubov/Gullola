namespace FlowerShop.Domain.Enums;

public enum OrderStatus
{
    Draft = 0,
    PendingPayment = 1,
    Accepted = 2,
    Assembling = 3,
    QualityControl = 4,
    PhotoReady = 5,
    ReadyForDispatch = 6,
    AssignedToCourier = 7,
    CourierEnRoute = 8,
    Delivered = 9,
    Cancelled = 10,
    DeliveryFailed = 11,
    RefundPending = 12,
    PartiallyRefunded = 13,
    Refunded = 14,
    Confirmed = 15,
    Preparing = 16,
    AwaitingCustomerApproval = 17,
    InTransit = 18
}
