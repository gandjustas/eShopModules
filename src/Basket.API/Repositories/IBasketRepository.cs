using eShop.Basket.API.Model;

namespace eShop.Basket.API.Repositories;

internal interface IBasketRepository
{
    Task<CustomerBasket> GetBasketAsync(string customerId);
    Task<CustomerBasket> UpdateBasketAsync(CustomerBasket basket);
    Task<bool> DeleteBasketAsync(string id);

    /// <summary>Adds the quantity of the product to the basket of the customer, which is made when there is none.</summary>
    Task<CustomerBasket> AddItemAsync(string customerId, int productId, int quantity);
}
