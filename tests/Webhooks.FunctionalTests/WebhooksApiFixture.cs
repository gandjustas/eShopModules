using eShop.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace eShop.Webhooks.FunctionalTests;

public sealed class WebhooksApiFixture : ShopApiFixture
{
    /// <summary>The clients of the tests: it answers what a test says and remembers what was sent.</summary>
    public RecordingSender Sender { get; } = new();

    public WebhooksApiFixture()
        : base("Webhooks.API")
    {
    }

    protected override void ConfigureSettings(IWebHostBuilder builder)
        => builder
            // The worker waits an hour between its looks: the tests of the deliveries drive it by hand
            .UseSetting("WebhookDeliveryOptions:PollSeconds", "3600")
            .UseSetting("WebhookDeliveryOptions:MaxAttempts", "3")
            .UseSetting("WebhookDeliveryOptions:RetryDelaySeconds", "2")
            .UseSetting("WebhookDeliveryOptions:BatchSize", "50");

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.RemoveAll<IWebhooksSender>();
        services.AddSingleton<RecordingSender>(Sender);
        services.AddSingleton<IWebhooksSender>(Sender);
        services.RemoveAll<IGrantUrlTesterService>();
        services.AddSingleton<IGrantUrlTesterService, ConfigurableGrantUrlTester>();
        services.AddSingleton<IStartupFilter>(new TestAuthenticationStartupFilter());
        AcceptAnyAuthenticatedUserAsBearer(services);
    }

    private sealed class TestAuthenticationStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.UseMiddleware<TestAuthenticationMiddleware>();
                next(app);
            };
    }
}

public sealed class ConfigurableGrantUrlTester : IGrantUrlTesterService
{
    public Task<bool> TestGrantUrl(string urlHook, string url, string token) =>
        Task.FromResult(!url.Contains("reject", StringComparison.OrdinalIgnoreCase));
}
