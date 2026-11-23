namespace Webhooks.API.Model;

/// <summary>
/// One hook for one client: the event of an order queued for a subscription. The worker sends it and keeps what came
/// of it here. The address and the token are copied from the subscription, so the delivery does not depend on it.
/// </summary>
internal class WebhookDelivery
{
    public long Id { get; set; }

    public int SubscriptionId { get; set; }

    public WebhookType Type { get; set; }

    [Required]
    public string DestUrl { get; set; }

    public string Token { get; set; }

    /// <summary>The hook as it is posted: the WebhookData serialized.</summary>
    [Required]
    public string Payload { get; set; }

    public DeliveryStatus Status { get; set; }

    /// <summary>How many times it was taken to be sent, the one that is under way counts.</summary>
    public int Attempts { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>When it can be taken: for a delivery that waits for another try, and for one that is under way, when its lease ends.</summary>
    public DateTime NextAttemptAt { get; set; }

    public DateTime? SentAt { get; set; }

    public string Error { get; set; }
}

internal enum DeliveryStatus
{
    Pending = 0,
    Sent = 1,
    Failed = 2
}
