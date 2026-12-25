using eShop.Catalog.API.Services;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // Avoid loading full database config and migrations if startup
        // is being invoked from build-time OpenAPI generation
        if (builder.Environment.IsBuild())
        {
            builder.Services.AddDbContext<CatalogContext>();
            return;
        }

        builder.AddNpgsqlDbContext<CatalogContext>("catalogdb", configureDbContextOptions: dbContextOptionsBuilder =>
        {
            dbContextOptionsBuilder.UseNpgsql(builder =>
            {
                builder.UseVector();
            });
        });

        // REVIEW: This is done for development ease but shouldn't be here in production
        builder.Services.AddMigration<CatalogContext, CatalogContextSeed>();

        // Add the integration services that consume the DbContext
        builder.Services.AddKeyedTransient<IIntegrationEventLogService, IntegrationEventLogService<CatalogContext>>("catalog-api");

        builder.Services.AddTransient<ICatalogIntegrationEventService, CatalogIntegrationEventService>();

        // MODULE-JOIN(join-name-registry): OrderStatusChangedToAwaitingValidationIntegrationEvent is a type of catalog-api and WebApp (the host): AddSubscription keys its registry by typeof(T).Name (src/EventBus/Extensions/EventBusBuilderExtensions.cs:35), and one process holds one type of a name.
        // catalog-api at src/Catalog.API/Extensions/Extensions.cs:32; WebApp (the host) at src/WebApp/Extensions/Extensions.cs:45; the types: src/Catalog.API/IntegrationEvents/Events/OrderStatusChangedToAwaitingValidationIntegrationEvent.cs, src/WebApp/Services/OrderStatus/IntegrationEvents/Events/OrderStatusChangedToAwaitingValidationIntegrationEvent.cs. The last AddSubscription of the name wins: the name resolves to that module's type, and what the other modules registered for their own OrderStatusChangedToAwaitingValidationIntegrationEvent is never called — silently.
        // Make the modules use one OrderStatusChangedToAwaitingValidationIntegrationEvent (a project of contracts they share), or key the registry at src/EventBus/Extensions/EventBusBuilderExtensions.cs:35 by what two types do not share (typeof(T).FullName); then run join again.
        // At src/Catalog.API/Extensions/Extensions.cs:45, now: .AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>()
        // At src/WebApp/Extensions/Extensions.cs:45, now: eventBus.AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>();
        // Then delete this comment.
        // MODULE-JOIN(join-name-registry): OrderStatusChangedToPaidIntegrationEvent is a type of catalog-api and webhooks-api and WebApp (the host): AddSubscription keys its registry by typeof(T).Name (src/EventBus/Extensions/EventBusBuilderExtensions.cs:35), and one process holds one type of a name.
        // catalog-api at src/Catalog.API/Extensions/Extensions.cs:33; webhooks-api at src/Webhooks.API/Extensions/Extensions.cs:22; WebApp (the host) at src/WebApp/Extensions/Extensions.cs:46; the types: src/Catalog.API/IntegrationEvents/Events/OrderStatusChangedToPaidIntegrationEvent.cs, src/Webhooks.API/IntegrationEvents/OrderStatusChangedToPaidIntegrationEvent.cs, src/WebApp/Services/OrderStatus/IntegrationEvents/Events/OrderStatusChangedToPaidIntegrationEvent.cs. The last AddSubscription of the name wins: the name resolves to that module's type, and what the other modules registered for their own OrderStatusChangedToPaidIntegrationEvent is never called — silently.
        // Make the modules use one OrderStatusChangedToPaidIntegrationEvent (a project of contracts they share), or key the registry at src/EventBus/Extensions/EventBusBuilderExtensions.cs:35 by what two types do not share (typeof(T).FullName); then run join again.
        // At src/Catalog.API/Extensions/Extensions.cs:46, now: .AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();
        // At src/Webhooks.API/Extensions/Extensions.cs:28, now: eventBus.AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();
        // At src/WebApp/Extensions/Extensions.cs:46, now: eventBus.AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();
        // Then delete this comment.
        builder.AddRabbitMqEventBus("eventbus")
               .AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>()
               .AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();

        builder.Services.AddOptions<CatalogOptions>()
            .BindConfiguration(nameof(CatalogOptions));

        builder.Services.AddScoped<ICatalogAI, CatalogAI>();
    }
}
