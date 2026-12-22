using Microsoft.Extensions.DependencyInjection.Extensions;
using eShop.Catalog.API.Services;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, CatalogSeed>());

        // Add the integration services that consume the DbContext
        // Keyed: the event log is shared, and each module takes it under its own name
        builder.Services.AddKeyedTransient<IIntegrationEventLogService, IntegrationEventLogService<DbContext>>("catalog");

        builder.Services.AddTransient<ICatalogIntegrationEventService, CatalogIntegrationEventService>();

        builder.Services.AddScoped<eShop.Contracts.Catalog.IStockService, LocalStockService>();

        builder.AddRabbitMqEventBus("eventbus")
               .AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>()
               .AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();

        builder.Services.AddOptions<CatalogOptions>()
            .BindConfiguration(nameof(CatalogOptions));

        builder.Services.AddScoped<ICatalogAI, CatalogAI>();
    }
}
