using eShop.Contracts.Ordering;

namespace eShop.WebApp.Services.OrderStatus;

// Ordering tells the storefront after the commit of an order: the pages the buyer has open refresh
internal sealed class OrderStatusListener(OrderStatusNotificationService notifications) : IOrderStatusListener
{
    public Task OrderStatusChangedAsync(string buyerIdentity)
        => notifications.NotifyOrderStatusChangedAsync(buyerIdentity);
}
