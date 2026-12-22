using eShop.Basket.API.Repositories;
using FusionModules;

[assembly: HostingStartup(typeof(Basket.API.Module))]

namespace Basket.API;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<IBasketRepository, RedisBasketRepository>();

        // The storefront in the same process uses the basket through the contract, not through gRPC
        builder.Services.AddSingleton<eShop.Contracts.Basket.IBasketService, LocalBasketService>();
    }

    protected override void Configure(IApplicationBuilder app)
    {
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapGrpcService<BasketService>();
        });
    }
}
