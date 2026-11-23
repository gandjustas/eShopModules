namespace eShop.Contracts.Payment;

// The payment of an order, in the process of the caller
public interface IPaymentService
{
    /// <summary>Pays the order. Answers whether the payment went through.</summary>
    Task<bool> PayAsync(int orderId);
}
