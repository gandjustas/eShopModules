using Microsoft.Extensions.DependencyInjection.Extensions;
using eShop.Catalog.API.Services;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, CatalogSeed>());

        // Add the integration services that consume the DbContext
        // С ключом: журнал событий общий, но сервисы модулей получают его под своим именем
        builder.Services.AddKeyedTransient<IIntegrationEventLogService, IntegrationEventLogService<DbContext>>("catalog");

        builder.Services.AddTransient<ICatalogIntegrationEventService, CatalogIntegrationEventService>();

        builder.Services.AddScoped<eShop.Contracts.Catalog.IStockService, LocalStockService>();

        builder.AddRabbitMqEventBus("eventbus")
               .AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>()
               .AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();

        builder.Services.AddOptions<CatalogOptions>()
            .BindConfiguration(nameof(CatalogOptions));

        if (builder.Configuration["OllamaEnabled"] is string ollamaEnabled && bool.Parse(ollamaEnabled))
        {
            builder.AddOllamaApiClient("embedding")
                .AddEmbeddingGenerator();
        }
        else if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("textEmbeddingModel")))
        {
            builder.AddOpenAIClientFromConfiguration("textEmbeddingModel")
                .AddEmbeddingGenerator();
        }

        builder.Services.AddScoped<ICatalogAI, CatalogAI>();
    }
}
