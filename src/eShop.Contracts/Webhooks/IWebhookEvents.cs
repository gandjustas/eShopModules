namespace eShop.Contracts.Webhooks;

// The hooks the clients subscribed to, in the process of the caller. It works on the DbContext of the caller's scope:
// the hook is queued in the transaction that made the event, so there is no hook for an event that was rolled back
public interface IWebhookEvents
{
    /// <summary>
    /// Queues the hook of the type for every subscription to it, one delivery to each client. Nothing is sent here, a worker
    /// does it after the commit, and tries again when a client does not answer. It does not save.
    /// </summary>
    Task EnqueueAsync(string hookType, object payload);
}

public static class WebhookTypes
{
    public const string OrderPaid = "OrderPaid";
    public const string OrderShipped = "OrderShipped";
}
