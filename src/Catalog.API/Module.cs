using FusionModules;

[assembly: HostingStartup(typeof(Catalog.API.Module))]

namespace Catalog.API;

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
            endpoints.MapCatalogApi();
        });
    }
}
