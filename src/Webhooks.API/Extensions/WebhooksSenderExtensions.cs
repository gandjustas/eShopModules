using Microsoft.Extensions.DependencyInjection;

namespace Webhooks.API.Extensions;

internal static class WebhooksSenderExtensions
{
    /// <summary>
    /// The sender and its client. The host gives every client the standard resilience, which retries a POST and would
    /// repeat a hook up to four times in one try of the worker, so a client that does not answer would get it again
    /// and again. The worker of the deliveries retries with a pause, a lease and a limit, and is the only one to do it.
    /// </summary>
    public static IServiceCollection AddWebhooksSender(this IServiceCollection services)
    {
        // RemoveAllResilienceHandlers is marked as experimental by Microsoft.Extensions.Http.Resilience: the test of the sender
        // fails when it stops removing the handler
#pragma warning disable EXTEXP0001
        services.AddHttpClient(WebhooksSender.ClientName).RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
        services.AddTransient<IWebhooksSender, WebhooksSender>();
        return services;
    }
}
