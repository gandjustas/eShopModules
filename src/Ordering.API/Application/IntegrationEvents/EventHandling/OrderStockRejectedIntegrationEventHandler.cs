namespace eShop.Ordering.API.Application.IntegrationEvents.EventHandling;

internal class OrderStockRejectedIntegrationEventHandler(
    IOrderCommands commands,
    ILogger<OrderStockRejectedIntegrationEventHandler> logger) : IIntegrationEventHandler<OrderStockRejectedIntegrationEvent>
{
    public async Task Handle(OrderStockRejectedIntegrationEvent @event)
    {
        logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

        var orderStockRejectedItems = @event.OrderStockItems
            .FindAll(c => !c.HasStock)
            .Select(c => c.ProductId)
            .ToList();

        await commands.SetStockRejectedAsync(@event.OrderId, orderStockRejectedItems);
    }
}
