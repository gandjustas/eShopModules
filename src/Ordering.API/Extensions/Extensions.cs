using Microsoft.Extensions.DependencyInjection.Extensions;
using FluentValidation;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;
        
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, OrderingSeed>());

        // Add the integration services that consume the DbContext
        // Keyed: the event log is shared, and each module takes it under its own name
        services.AddKeyedTransient<IIntegrationEventLogService, IntegrationEventLogService<DbContext>>("ordering");

        services.AddTransient<IOrderingIntegrationEventService, OrderingIntegrationEventService>();

        builder.AddRabbitMqEventBus("eventbus");

        services.AddTransient<IIdentityService, IdentityService>();

        services.AddScoped<IOrderCommands, OrderCommands>();

        // The validators of the commands, they are run by OrderCommands (validators based on FluentValidation library)
        services.AddValidatorsFromAssemblyContaining<CancelOrderCommandValidator>(includeInternalTypes: true);

        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IRequestManager, RequestManager>();
    }
}
