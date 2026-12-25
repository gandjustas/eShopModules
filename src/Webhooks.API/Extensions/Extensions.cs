internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {

        builder.AddRabbitMqEventBus("eventbus")
               .AddEventBusSubscriptions();

        builder.AddNpgsqlDbContext<WebhooksContext>("webhooksdb");

        builder.Services.AddMigration<WebhooksContext>();

        builder.Services.AddTransient<IGrantUrlTesterService, GrantUrlTesterService>();
        builder.Services.AddTransient<IWebhooksRetriever, WebhooksRetriever>();
        builder.Services.AddTransient<IWebhooksSender, WebhooksSender>();
    }

    private static void AddEventBusSubscriptions(this IEventBusBuilder eventBus)
    {
        eventBus.AddSubscription<ProductPriceChangedIntegrationEvent, ProductPriceChangedIntegrationEventHandler>();
        // MODULE-JOIN(join-name-registry): OrderStatusChangedToShippedIntegrationEvent is a type of webhooks-api and WebApp (the host): AddSubscription keys its registry by typeof(T).Name (src/EventBus/Extensions/EventBusBuilderExtensions.cs:35), and one process holds one type of a name.
        // webhooks-api at src/Webhooks.API/Extensions/Extensions.cs:21; WebApp (the host) at src/WebApp/Extensions/Extensions.cs:48; the types: src/Webhooks.API/IntegrationEvents/OrderStatusChangedToShippedIntegrationEvent.cs, src/WebApp/Services/OrderStatus/IntegrationEvents/Events/OrderStatusChangedToShippedIntegrationEvent.cs. The last AddSubscription of the name wins: the name resolves to that module's type, and what the other modules registered for their own OrderStatusChangedToShippedIntegrationEvent is never called — silently.
        // Make the modules use one OrderStatusChangedToShippedIntegrationEvent (a project of contracts they share), or key the registry at src/EventBus/Extensions/EventBusBuilderExtensions.cs:35 by what two types do not share (typeof(T).FullName); then run join again.
        // At src/Webhooks.API/Extensions/Extensions.cs:27, now: eventBus.AddSubscription<OrderStatusChangedToShippedIntegrationEvent, OrderStatusChangedToShippedIntegrationEventHandler>();
        // At src/WebApp/Extensions/Extensions.cs:48, now: eventBus.AddSubscription<OrderStatusChangedToShippedIntegrationEvent, OrderStatusChangedToShippedIntegrationEventHandler>();
        // Then delete this comment.
        eventBus.AddSubscription<OrderStatusChangedToShippedIntegrationEvent, OrderStatusChangedToShippedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();
    }
}
