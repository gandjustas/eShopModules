namespace Webhooks.API.Services;

internal class WebhooksSender(IHttpClientFactory httpClientFactory, ILogger<WebhooksSender> logger) : IWebhooksSender
{
    /// <summary>The client of the hooks: it has no resilience of its own, the table of the deliveries retries.</summary>
    public const string ClientName = "webhooks";

    public async Task<bool> SendAsync(string destUrl, string token, string json, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(ClientName);
        using var request = new HttpRequestMessage()
        {
            RequestUri = new Uri(destUrl, UriKind.Absolute),
            Method = HttpMethod.Post,
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Add("X-eshop-whtoken", token);
        }

        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Sending hook to {DestUrl}", destUrl);
        }

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("The client {DestUrl} answered {StatusCode} to the hook", destUrl, (int)response.StatusCode);
        }

        return response.IsSuccessStatusCode;
    }
}
