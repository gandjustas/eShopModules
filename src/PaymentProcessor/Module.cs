using FusionModules;

[assembly: HostingStartup(typeof(PaymentProcessor.Module))]

namespace PaymentProcessor;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        // MODULE-JOIN(join-name-registry): OrderStatusChangedToStockConfirmedIntegrationEvent is a type of payment-processor and WebApp (the host): AddSubscription keys its registry by typeof(T).Name (src/EventBus/Extensions/EventBusBuilderExtensions.cs:35), and one process holds one type of a name.
        // payment-processor at src/PaymentProcessor/Module.cs:12; WebApp (the host) at src/WebApp/Extensions/Extensions.cs:47; the types: src/PaymentProcessor/IntegrationEvents/Events/OrderStatusChangedToStockConfirmedIntegrationEvent.cs, src/WebApp/Services/OrderStatus/IntegrationEvents/Events/OrderStatusChangedToStockConfirmedIntegrationEvent.cs. The last AddSubscription of the name wins: the name resolves to that module's type, and what the other modules registered for their own OrderStatusChangedToStockConfirmedIntegrationEvent is never called — silently.
        // Make the modules use one OrderStatusChangedToStockConfirmedIntegrationEvent (a project of contracts they share), or key the registry at src/EventBus/Extensions/EventBusBuilderExtensions.cs:35 by what two types do not share (typeof(T).FullName); then run join again.
        // At src/PaymentProcessor/Module.cs:18, now: .AddSubscription<OrderStatusChangedToStockConfirmedIntegrationEvent, OrderStatusChangedToStockConfirmedIntegrationEventHandler>();
        // At src/WebApp/Extensions/Extensions.cs:47, now: eventBus.AddSubscription<OrderStatusChangedToStockConfirmedIntegrationEvent, OrderStatusChangedToStockConfirmedIntegrationEventHandler>();
        // Then delete this comment.
        builder.AddRabbitMqEventBus("EventBus")
            .AddSubscription<OrderStatusChangedToStockConfirmedIntegrationEvent, OrderStatusChangedToStockConfirmedIntegrationEventHandler>();

        builder.Services.AddOptions<PaymentOptions>()
            .BindConfiguration(nameof(PaymentOptions));
    }
}
