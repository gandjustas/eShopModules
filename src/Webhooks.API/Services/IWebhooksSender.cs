namespace Webhooks.API.Services;

internal interface IWebhooksSender
{
    /// <summary>Posts the hook to the client. True when the client took it, false or an exception when it did not.</summary>
    Task<bool> SendAsync(string destUrl, string token, string json, CancellationToken cancellationToken);
}
