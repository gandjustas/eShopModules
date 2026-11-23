namespace eShop.Contracts.Basket;

// The basket of a buyer. The buyer is an argument: over the network the token said who it was,
// in the process the storefront already knows
public interface IBasketService
{
    Task<IReadOnlyCollection<BasketQuantity>> GetBasketAsync(string buyerId);
    Task UpdateBasketAsync(string buyerId, IReadOnlyCollection<BasketQuantity> items);

    /// <summary>
    /// Puts more of a product into the basket, which is made when there is none. The adds that arrive together are all
    /// counted: unlike a read of the basket followed by an update, which loses all but one of them.
    /// </summary>
    Task AddItemAsync(string buyerId, int productId, int quantity);
    Task DeleteBasketAsync(string buyerId);
}

public record BasketQuantity(int ProductId, int Quantity);
