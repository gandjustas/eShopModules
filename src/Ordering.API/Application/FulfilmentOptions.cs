namespace eShop.Ordering.API.Application;

internal class FulfilmentOptions
{
    /// <summary>
    /// How long the payment of an order may be under way before another worker takes the order and asks the gateway again
    /// (with the same key). It is longer than the gateway takes to answer.
    /// </summary>
    public TimeSpan PaymentLease { get; set; } = TimeSpan.FromMinutes(2);
}
