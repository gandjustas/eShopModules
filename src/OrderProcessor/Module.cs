using FusionModules;
using Microsoft.AspNetCore.Hosting;

[assembly: HostingStartup(typeof(OrderProcessor.Module))]

namespace OrderProcessor;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.AddApplicationServices();
    }
}
