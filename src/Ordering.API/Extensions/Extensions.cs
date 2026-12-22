using Microsoft.Extensions.DependencyInjection.Extensions;
using eShop.Contracts.Ordering;
using FluentValidation;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;
        
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, OrderingSeed>());

        services.AddScoped<OrderCommands>();
        services.AddOptions<FulfilmentOptions>().BindConfiguration(nameof(FulfilmentOptions));

        // The order is checked by OrderCommands before anything is written (validators based on FluentValidation library)
        services.AddSingleton<IValidator<CreateOrderRequest>, CreateOrderRequestValidator>();

        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<IRequestManager, RequestManager>();
    }
}
