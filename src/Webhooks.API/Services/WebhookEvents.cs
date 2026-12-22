using eShop.Contracts.Webhooks;

namespace Webhooks.API.Services;

// Queues the hooks on the DbContext of the caller's scope: they are saved and committed, or rolled back, with the event
internal sealed class WebhookEvents(DbContext db) : IWebhookEvents
{
    public async Task EnqueueAsync(string hookType, object payload)
    {
        var type = Enum.Parse<WebhookType>(hookType, ignoreCase: true);
        var subscriptions = await db.Subscriptions.Where(s => s.Type == type).ToListAsync();
        if (subscriptions.Count == 0)
        {
            return;
        }

        // Every client gets the same hook
        var hook = JsonSerializer.Serialize(new WebhookData(type, payload));
        var now = DateTime.UtcNow;

        db.Deliveries.AddRange(subscriptions.Select(subscription => new WebhookDelivery
        {
            SubscriptionId = subscription.Id,
            Type = type,
            DestUrl = subscription.DestUrl,
            Token = subscription.Token,
            Payload = hook,
            Status = DeliveryStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now
        }));
    }
}
