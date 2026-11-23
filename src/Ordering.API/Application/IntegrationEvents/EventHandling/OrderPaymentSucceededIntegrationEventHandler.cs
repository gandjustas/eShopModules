namespace eShop.Ordering.API.Application.IntegrationEvents.EventHandling;

internal class OrderPaymentSucceededIntegrationEventHandler(
    IOrderCommands commands,
    ILogger<OrderPaymentSucceededIntegrationEventHandler> logger) :
    IIntegrationEventHandler<OrderPaymentSucceededIntegrationEvent>
{
    public async Task Handle(OrderPaymentSucceededIntegrationEvent @event)
    {
        logger.LogInformation("Handling integration event: {IntegrationEventId} - ({@IntegrationEvent})", @event.Id, @event);

        await commands.SetPaidAsync(@event.OrderId);
    }
}
