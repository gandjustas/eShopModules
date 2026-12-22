namespace eShop.Contracts.Ordering;

// The orders of a buyer. The buyer is an argument: over the network the token said who it was,
// in the process the storefront already knows
public interface IOrderingService
{
    Task<OrderRecord[]> GetOrdersAsync(string buyerId);
    Task CreateOrderAsync(CreateOrderRequest request, Guid requestId);

    /// <summary>The numbers of the submitted orders that have waited for the grace period or longer.</summary>
    Task<IReadOnlyList<int>> GetOrdersAfterGracePeriodAsync(TimeSpan gracePeriod);

    /// <summary>
    /// Pays a submitted order: it becomes paid, or cancelled with its stock given back when the payment fails.
    /// Answers false when there is nothing to do, the order is not there or is not submitted any more.
    /// </summary>
    Task<bool> StartFulfilmentAsync(int orderId);
}

public record OrderRecord(int OrderNumber, DateTime Date, string Status, decimal Total);

public record CreateOrderRequest(
    string UserId,
    string UserName,
    string City,
    string Street,
    string State,
    string Country,
    string ZipCode,
    string CardNumber,
    string CardHolderName,
    DateTime CardExpiration,
    string CardSecurityNumber,
    int CardTypeId,
    string Buyer,
    IReadOnlyList<OrderItem> Items);

public record OrderItem(int ProductId, string ProductName, decimal UnitPrice, int Quantity);
