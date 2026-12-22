namespace eShop.Ordering.API.Application.Commands;

/// <summary>
/// The operations that change the orders. Each one that writes is one transaction: it either does everything
/// or leaves nothing behind. The operations that carry the id of a request are made once per id.
/// </summary>
internal interface IOrderCommands
{
    /// <summary>Creates the order of the request. Answers true also when the request has been made before.</summary>
    Task<bool> CreateOrderAsync(CreateOrderCommand command, Guid requestId);

    Task<bool> CancelOrderAsync(CancelOrderCommand command, Guid requestId);

    Task<bool> ShipOrderAsync(ShipOrderCommand command, Guid requestId);

    /// <summary>Prices the items as an order without keeping anything.</summary>
    Task<OrderDraftDTO> CreateOrderDraftAsync(CreateOrderDraftCommand command);

    /// <summary>
    /// Pays a submitted order: it becomes paid, or cancelled with its stock given back when the payment fails.
    /// Answers false when the order is not there or is not submitted any more.
    /// </summary>
    Task<bool> StartFulfilmentAsync(int orderNumber);
}
