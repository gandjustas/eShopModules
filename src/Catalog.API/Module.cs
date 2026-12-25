using FusionModules;
using Microsoft.Extensions.FileProviders;

[assembly: HostingStartup(typeof(Catalog.API.Module))]

namespace Catalog.API;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.AddApplicationServices();
        builder.Services.AddSingleton<eShop.WebAppComponents.Services.ICatalogService, eShop.Catalog.API.Services.LocalCatalogService>();

        if (!(builder.Environment.IsBuild()))
        {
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
        }
        builder.Services.AddKeyedSingleton<IFileProvider>("pics", (services, _) =>
            new PhysicalFileProvider(Path.Combine(
                Path.GetDirectoryName(typeof(global::Catalog.API.Module).Assembly.Location)!, "Pics")));
    }

    protected override void Configure(IApplicationBuilder app)
    {
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapCatalogApi();
        });
    }
}
