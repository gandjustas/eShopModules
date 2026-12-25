using FusionModules;

[assembly: HostingStartup(typeof(Webhooks.API.Module))]

namespace Webhooks.API;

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
            var webHooks = endpoints.NewVersionedApi("Web Hooks");

            webHooks.MapWebHooksApiV1()
                    .RequireAuthorization();
        });
    }
}
