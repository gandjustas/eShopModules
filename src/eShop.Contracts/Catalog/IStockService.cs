namespace eShop.Contracts.Catalog;

// The stock of the catalog for the ordering of a product, in the process of the caller: it works on the same
// DbContext, so it is part of the transaction of the order that asks
public interface IStockService
{
    /// <summary>The products that have less in stock than the items ask for. A product that is not in the catalog is not missing.</summary>
    Task<IReadOnlyCollection<int>> FindMissingAsync(IReadOnlyCollection<StockItem> items);

    /// <summary>
    /// Takes the items out of the stock. It does not save: the transaction of the caller does. When one of the products has
    /// less than asked, nothing of it is taken and <see cref="NotEnoughStockException"/> is thrown.
    /// </summary>
    Task TakeAsync(IReadOnlyCollection<StockItem> items);

    /// <summary>Puts the items back into the stock, what an order took when it does not go through. It does not save.</summary>
    Task ReturnAsync(IReadOnlyCollection<StockItem> items);
}

public record StockItem(int ProductId, int Units);

public sealed class NotEnoughStockException(int productId, int units)
    : InvalidOperationException($"There is not enough stock of the product {productId} for {units} units")
{
    public int ProductId { get; } = productId;
}
