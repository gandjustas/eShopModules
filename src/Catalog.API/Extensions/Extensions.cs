using Microsoft.Extensions.DependencyInjection.Extensions;
using eShop.Catalog.API.Services;

internal static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        // The DbContext is the host's: it composes the model from the entity configurations of the modules
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<IModuleSeeder, CatalogSeed>());

        // Add the integration services that consume the DbContext
        builder.Services.AddScoped<eShop.Contracts.Catalog.IStockService, LocalStockService>();

        builder.Services.AddOptions<CatalogOptions>()
            .BindConfiguration(nameof(CatalogOptions));

        builder.Services.AddScoped<ICatalogAI, CatalogAI>();
    }
}
