namespace eShop.Ordering.API.Application.IntegrationEvents.EventHandling;

internal class OrderStockConfirmedIntegrationEventHandler(
    IOrderCommands commands,
    ILogger<OrderStockConfirmedIntegrationEventHandler> logger) :
    IIntegrationEventHandler<OrderStockConfirmedIntegrationEvent>
{
    public async Task Handle(OrderStockConfirmedIntegrationEvent @event)
    {
        logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

        await commands.SetStockConfirmedAsync(@event.OrderId);
    }
}
