using eShop.Basket.API.Grpc;
using eShop.Contracts.Basket;
using BasketItem = eShop.Basket.API.Model.BasketItem;

namespace eShop.Basket.FunctionalTests;

public sealed class RedisBasketRepositoryTests(RedisFixture fixture) : IClassFixture<RedisFixture>
{
    [Fact]
    public async Task UpdateGetAndDeleteRoundTrip()
    {
        var repository = new RedisBasketRepository(
            NullLogger<RedisBasketRepository>.Instance,
            fixture.Connection);
        var buyerId = $"buyer-{Guid.NewGuid():N}";
        var basket = new CustomerBasket
        {
            BuyerId = buyerId,
            Items =
            [
                new BasketItem
                {
                    ProductId = 42,
                    Quantity = 3,
                    ProductName = "Test product",
                    UnitPrice = 12.50m
                }
            ]
        };

        var updated = await repository.UpdateBasketAsync(basket);
        var loaded = await repository.GetBasketAsync(buyerId);
        var deleted = await repository.DeleteBasketAsync(buyerId);
        var afterDelete = await repository.GetBasketAsync(buyerId);

        Assert.NotNull(updated);
        Assert.NotNull(loaded);
        Assert.Equal(42, loaded.Items.Single().ProductId);
        Assert.Equal(3, loaded.Items.Single().Quantity);
        Assert.True(deleted);
        Assert.Null(afterDelete);
    }

    [Fact]
    public async Task AddToABasketThatIsNotThereMakesIt()
    {
        var repository = new RedisBasketRepository(NullLogger<RedisBasketRepository>.Instance, fixture.Connection);
        var buyerId = $"buyer-{Guid.NewGuid():N}";

        await repository.AddItemAsync(buyerId, 42, 2);

        var loaded = await repository.GetBasketAsync(buyerId);
        Assert.Equal(buyerId, loaded.BuyerId);
        var item = Assert.Single(loaded.Items);
        Assert.Equal((42, 2), (item.ProductId, item.Quantity));
    }

    [Fact]
    public async Task AddToABasketKeepsWhatIsInIt()
    {
        var repository = new RedisBasketRepository(NullLogger<RedisBasketRepository>.Instance, fixture.Connection);
        var buyerId = $"buyer-{Guid.NewGuid():N}";
        await repository.UpdateBasketAsync(new CustomerBasket
        {
            BuyerId = buyerId,
            Items = [new BasketItem { ProductId = 7, Quantity = 1 }, new BasketItem { ProductId = 8, Quantity = 4 }]
        });

        await repository.AddItemAsync(buyerId, 7, 2);
        await repository.AddItemAsync(buyerId, 9, 1);

        var items = (await repository.GetBasketAsync(buyerId)).Items.OrderBy(item => item.ProductId).Select(item => (item.ProductId, item.Quantity));
        Assert.Equal([(7, 3), (8, 4), (9, 1)], items);
    }

    [Fact]
    public async Task AddsThatArriveTogetherAreAllCounted()
    {
        var repository = new RedisBasketRepository(NullLogger<RedisBasketRepository>.Instance, fixture.Connection);
        var buyerId = $"buyer-{Guid.NewGuid():N}";
        var go = new TaskCompletionSource();

        // Twenty clicks on two products at the same moment, on a basket that does not exist yet
        var adds = Enumerable.Range(0, 20)
            .Select(i => Task.Run(async () =>
            {
                await go.Task;
                await repository.AddItemAsync(buyerId, i % 2 == 0 ? 1 : 2, 1);
            }))
            .ToList();
        go.SetResult();
        await Task.WhenAll(adds);

        var items = (await repository.GetBasketAsync(buyerId)).Items.OrderBy(item => item.ProductId).Select(item => (item.ProductId, item.Quantity));
        Assert.Equal([(1, 10), (2, 10)], items);
    }

    [Fact]
    public async Task TheContractAddsToTheBasketOfTheBuyer()
    {
        var repository = new RedisBasketRepository(NullLogger<RedisBasketRepository>.Instance, fixture.Connection);
        var basket = new LocalBasketService(repository);
        var buyerId = $"buyer-{Guid.NewGuid():N}";

        await basket.AddItemAsync(buyerId, 5, 1);
        await basket.AddItemAsync(buyerId, 5, 1);

        Assert.Equal([new BasketQuantity(5, 2)], await basket.GetBasketAsync(buyerId));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => basket.AddItemAsync(buyerId, 5, 0));
    }

    [Fact]
    public async Task MissingBasketReturnsNullAndDeleteReturnsFalse()
    {
        var repository = new RedisBasketRepository(
            NullLogger<RedisBasketRepository>.Instance,
            fixture.Connection);
        var buyerId = $"missing-{Guid.NewGuid():N}";

        Assert.Null(await repository.GetBasketAsync(buyerId));
        Assert.False(await repository.DeleteBasketAsync(buyerId));
    }
}
