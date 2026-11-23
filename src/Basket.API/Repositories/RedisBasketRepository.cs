using System.Text.Json.Serialization;
using eShop.Basket.API.Model;

namespace eShop.Basket.API.Repositories;

internal class RedisBasketRepository(ILogger<RedisBasketRepository> logger, IConnectionMultiplexer redis) : IBasketRepository
{
    private readonly IDatabase _database = redis.GetDatabase();

    // implementation:

    // - /basket/{id} "string" per unique basket
    private static RedisKey BasketKeyPrefix = "/basket/"u8.ToArray();
    // note on UTF8 here: library limitation (to be fixed) - prefixes are more efficient as blobs

    private static RedisKey GetBasketKey(string userId) => BasketKeyPrefix.Append(userId);

    public async Task<bool> DeleteBasketAsync(string id)
    {
        return await _database.KeyDeleteAsync(GetBasketKey(id));
    }

    public async Task<CustomerBasket> GetBasketAsync(string customerId)
    {
        using var data = await _database.StringGetLeaseAsync(GetBasketKey(customerId));

        if (data is null || data.Length == 0)
        {
            return null;
        }
        return JsonSerializer.Deserialize(data.Span, BasketSerializationContext.Default.CustomerBasket);
    }

    // The basket is one string: the add reads it, changes it and writes it only if nobody changed it in between (the
    // transaction of Redis with the condition that the string is still what was read), else it starts again. Of the adds that
    // arrive together one gets through at every turn, so none is lost and every one is done in as many turns as there are
    // adds around it
    private const int MaxAddAttempts = 100;

    public async Task<CustomerBasket> AddItemAsync(string customerId, int productId, int quantity)
    {
        var key = GetBasketKey(customerId);

        for (var attempt = 0; attempt < MaxAddAttempts; attempt++)
        {
            var current = await _database.StringGetAsync(key);
            var basket = current.IsNullOrEmpty
                ? new CustomerBasket(customerId)
                : JsonSerializer.Deserialize(((byte[])current!).AsSpan(), BasketSerializationContext.Default.CustomerBasket);

            if (basket.Items.FirstOrDefault(item => item.ProductId == productId) is { } existing)
            {
                existing.Quantity += quantity;
            }
            else
            {
                basket.Items.Add(new Model.BasketItem { ProductId = productId, Quantity = quantity });
            }

            var transaction = _database.CreateTransaction();
            transaction.AddCondition(current.IsNullOrEmpty ? Condition.KeyNotExists(key) : Condition.StringEqual(key, current));
            _ = transaction.StringSetAsync(key, JsonSerializer.SerializeToUtf8Bytes(basket, BasketSerializationContext.Default.CustomerBasket));

            if (await transaction.ExecuteAsync())
            {
                return basket;
            }
        }

        throw new InvalidOperationException($"The basket of {customerId} keeps being changed by others, the item was not added");
    }

    public async Task<CustomerBasket> UpdateBasketAsync(CustomerBasket basket)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(basket, BasketSerializationContext.Default.CustomerBasket);
        var created = await _database.StringSetAsync(GetBasketKey(basket.BuyerId), json);

        if (!created)
        {
            logger.LogInformation("Problem occurred persisting the item.");
            return null;
        }


        logger.LogInformation("Basket item persisted successfully.");
        return await GetBasketAsync(basket.BuyerId);
    }
}

[JsonSerializable(typeof(CustomerBasket))]
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
internal partial class BasketSerializationContext : JsonSerializerContext
{

}
