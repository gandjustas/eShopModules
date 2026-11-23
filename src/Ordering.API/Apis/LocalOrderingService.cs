using eShop.Contracts.Ordering;

namespace eShop.Ordering.API.Apis;

// The orders for the storefront in the same process: the same commands that answer the HTTP API (the number of the card is
// masked, a request id is made once) and the same query for the list, without the network.
// A scope per call, like an HTTP request. What is wrong with an order is thrown as OrderingDomainException
internal sealed class LocalOrderingService(IServiceScopeFactory scopes) : IOrderingService
{
    public async Task<OrderRecord[]> GetOrdersAsync(string buyerId)
    {
        await using var scope = scopes.CreateAsyncScope();
        var orders = await scope.ServiceProvider.GetRequiredService<IOrderQueries>().GetOrdersFromUserAsync(buyerId);
        return [.. orders.Select(order => new OrderRecord(order.OrderNumber, order.Date, order.Status, (decimal)order.Total))];
    }

    public async Task CreateOrderAsync(CreateOrderRequest request, Guid requestId)
    {
        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<OrderCommands>().CreateOrderAsync(request, requestId);
    }

    public async Task<bool> StartFulfilmentAsync(int orderId)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OrderCommands>().StartFulfilmentAsync(orderId);
    }

    public async Task<IReadOnlyList<int>> GetOrdersAfterGracePeriodAsync(TimeSpan gracePeriod)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var until = DateTime.UtcNow - gracePeriod;
        return await context.Orders
            .Where(order => order.OrderStatus == OrderStatus.Submitted && order.OrderDate <= until)
            .Select(order => order.Id)
            .ToListAsync();
    }
}
