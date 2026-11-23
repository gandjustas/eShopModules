using eShop.Contracts.Payment;

namespace eShop.PaymentProcessor;

// Business feature comment:
// Here we're simulating that we'd be performing the payment against any payment gateway.
// Instead of a real payment we just take the setting to simulate the payment: it can be successful or it can fail
internal sealed class PaymentService(IOptionsMonitor<PaymentOptions> options, ILogger<PaymentService> logger) : IPaymentService
{
    public Task<bool> PayAsync(int orderId, string idempotencyKey)
    {
        var succeeded = options.CurrentValue.PaymentSucceeded;
        logger.LogInformation("The payment of the order {OrderId} ({Key}) {Result}", orderId, idempotencyKey, succeeded ? "succeeded" : "failed");
        return Task.FromResult(succeeded);
    }
}
