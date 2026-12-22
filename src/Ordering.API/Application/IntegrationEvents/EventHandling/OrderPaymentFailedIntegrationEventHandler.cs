namespace eShop.Ordering.API.Application.IntegrationEvents.EventHandling;

internal class OrderPaymentFailedIntegrationEventHandler(
    IOrderCommands commands,
    ILogger<OrderPaymentFailedIntegrationEventHandler> logger) :
    IIntegrationEventHandler<OrderPaymentFailedIntegrationEvent>
{
    public async Task Handle(OrderPaymentFailedIntegrationEvent @event)
    {
        logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

        await commands.CancelOrderAsync(@event.OrderId);
    }
}
