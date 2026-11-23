using FusionModules;

[assembly: HostingStartup(typeof(Webhooks.API.Module))]

namespace Webhooks.API;

internal sealed class Module : ModuleBase
{

    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.AddRabbitMqEventBus("eventbus")
               .AddSubscription<ProductPriceChangedIntegrationEvent, ProductPriceChangedIntegrationEventHandler>();

        builder.Services.AddTransient<IGrantUrlTesterService, GrantUrlTesterService>();
        builder.Services.AddTransient<IWebhooksSender, WebhooksSender>();

        // The hooks of the events are queued in the transaction of the event and sent by a worker
        builder.Services.AddScoped<eShop.Contracts.Webhooks.IWebhookEvents, WebhookEvents>();
        builder.Services.AddOptions<WebhookDeliveryOptions>()
            .BindConfiguration(nameof(WebhookDeliveryOptions));
        builder.Services.AddSingleton<WebhookDeliveryService>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<WebhookDeliveryService>());
    }
    protected override void Configure(IApplicationBuilder app)
    {
        app.UseEndpoints(endpoints =>
        {
            var webHooks = endpoints.NewVersionedApi("Web Hooks");

            webHooks.MapWebHooksApiV1()
                    .RequireAuthorization(AuthenticationExtensions.BearerPolicy);
        });
    }
}
