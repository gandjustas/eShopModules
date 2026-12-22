namespace eShop.Contracts.Ordering;

// Ordering tells it, after the commit, that the status of an order of the buyer changed: the storefront
// refreshes the pages the buyer has open. The buyer is named by the identity the order keeps
public interface IOrderStatusListener
{
    Task OrderStatusChangedAsync(string buyerIdentity);
}
