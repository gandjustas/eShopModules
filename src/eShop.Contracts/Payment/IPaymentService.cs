namespace eShop.Contracts.Payment;

// The payment of an order, in the process of the caller
public interface IPaymentService
{
    /// <summary>
    /// Pays the order. Answers whether the payment went through; throws when the gateway did not answer, and then it is not
    /// known whether the order was paid. The same key is the same payment: a gateway that is asked again with it does not
    /// charge twice, so a payment whose answer was lost is asked again with the key it had.
    /// </summary>
    Task<bool> PayAsync(int orderId, string idempotencyKey);
}
