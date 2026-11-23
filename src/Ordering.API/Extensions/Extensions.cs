using Microsoft.Extensions.DependencyInjection.Extensions;
using FluentValidation;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;
        
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        services.AddScoped<OrderingUnitOfWork>();
        services.AddScoped<eShop.Ordering.Domain.Seedwork.IUnitOfWork>(sp => sp.GetRequiredService<OrderingUnitOfWork>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, OrderingSeed>());

        // Add the integration services that consume the DbContext
        // С ключом: журнал событий общий, но сервисы модулей получают его под своим именем
        services.AddKeyedTransient<IIntegrationEventLogService, IntegrationEventLogService<DbContext>>("ordering");

        services.AddTransient<IOrderingIntegrationEventService, OrderingIntegrationEventService>();

        builder.AddRabbitMqEventBus("eventbus")
               .AddEventBusSubscriptions();

        services.AddHttpContextAccessor();
        services.AddTransient<IIdentityService, IdentityService>();

        // MediatR is left for the domain events
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining(typeof(Extensions)));

        services.AddScoped<IOrderCommands, OrderCommands>();

        // The validators of the commands, they are run by OrderCommands (validators based on FluentValidation library)
        services.AddValidatorsFromAssemblyContaining<CancelOrderCommandValidator>(includeInternalTypes: true);

        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IBuyerRepository, BuyerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IRequestManager, RequestManager>();
    }

    private static void AddEventBusSubscriptions(this IEventBusBuilder eventBus)
    {
        eventBus.AddSubscription<GracePeriodConfirmedIntegrationEvent, GracePeriodConfirmedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStockConfirmedIntegrationEvent, OrderStockConfirmedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStockRejectedIntegrationEvent, OrderStockRejectedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderPaymentFailedIntegrationEvent, OrderPaymentFailedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderPaymentSucceededIntegrationEvent, OrderPaymentSucceededIntegrationEventHandler>();
    }
}
