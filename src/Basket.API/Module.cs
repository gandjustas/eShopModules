using FusionModules;

[assembly: HostingStartup(typeof(Basket.API.Module))]

namespace Basket.API;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.AddApplicationServices();
    }

    protected override void Configure(IApplicationBuilder app)
    {
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapGrpcService<BasketService>();
        });
    }
}
