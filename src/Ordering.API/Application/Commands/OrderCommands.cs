using Order = eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order;
using eShop.Ordering.API.Extensions;

namespace eShop.Ordering.API.Application.Commands;

/// <summary>
/// What the handlers and the behaviors of the pipeline did, in one place: validate the command, open the
/// transaction, remember the request id, change the order, commit, and only then send the events.
/// </summary>
internal class OrderCommands(
    OrderingUnitOfWork unitOfWork,
    IOrderRepository orders,
    IBuyerRepository buyers,
    IRequestManager requests,
    IOrderingIntegrationEventService integrationEvents,
    IServiceProvider services,
    ILogger<OrderCommands> logger) : IOrderCommands
{
    public Task<bool> CreateOrderAsync(CreateOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, async () =>
        {
            // The basket is emptied by the event that is sent after the commit
            await integrationEvents.AddAndSaveEventAsync(new OrderStartedIntegrationEvent(command.UserId));

            // The children of the order are added through the aggregate root, so its invariants hold
            var address = new Address(command.Street, command.City, command.State, command.Country, command.ZipCode);
            var order = new Order(address);

            foreach (var item in command.OrderItems)
            {
                order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, item.PictureUrl, item.Units);
            }

            orders.Add(order);

            // The orders of a new buyer that arrive together would all find no buyer and all insert one
            await buyers.LockAsync(command.UserId);
            var buyer = await buyers.FindAsync(command.UserId);
            var buyerExisted = buyer is not null;
            buyer ??= new Buyer(command.UserId, command.UserName);

            var payment = buyer.VerifyOrAddPaymentMethod(
                command.CardTypeId != 0 ? command.CardTypeId : 1,
                $"Payment Method on {DateTime.UtcNow}",
                command.CardNumber,
                command.CardSecurityNumber,
                command.CardHolderName,
                command.CardExpiration);

            if (!buyerExisted)
            {
                buyers.Add(buyer);
            }

            // The keys of the order, the buyer and the card are known once they are saved, and the order points at the other two
            await unitOfWork.SaveEntitiesAsync();
            order.SetPaymentMethodVerified(buyer.Id, payment.Id);
            await unitOfWork.SaveEntitiesAsync();

            await integrationEvents.AddAndSaveEventAsync(new OrderStatusChangedToSubmittedIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid));
            OrderingApiTrace.LogOrderBuyerAndPaymentValidatedOrUpdated(logger, buyer.Id, order.Id);
            return true;
        });

    public Task<bool> CancelOrderAsync(CancelOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, () => CancelAsync(command.OrderNumber));

    public Task<bool> ShipOrderAsync(ShipOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, () => ChangeAsync(
            command.OrderNumber,
            order => { order.SetShippedStatus(); return true; },
            (order, buyer) => new OrderStatusChangedToShippedIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid)));

    public Task<OrderDraftDTO> CreateOrderDraftAsync(CreateOrderDraftCommand command)
    {
        var order = Order.NewDraft();
        foreach (var item in command.Items.Select(i => i.ToOrderItemDTO()))
        {
            order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, item.PictureUrl, item.Units);
        }

        return Task.FromResult(OrderDraftDTO.FromOrder(order));
    }

    public Task<bool> CancelOrderAsync(int orderNumber)
        => InTransactionAsync(() => CancelAsync(orderNumber));

    public Task<bool> SetAwaitingValidationAsync(int orderNumber)
        => InTransactionAsync(() => ChangeAsync(
            orderNumber,
            order => order.SetAwaitingValidationStatus(),
            (order, buyer) => new OrderStatusChangedToAwaitingValidationIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid, StockOf(order))));

    public async Task<bool> SetStockConfirmedAsync(int orderNumber)
    {
        // Simulate a work time for confirming the stock, outside of the transaction
        await Task.Delay(10000);
        return await InTransactionAsync(() => ChangeAsync(
            orderNumber,
            order => order.SetStockConfirmedStatus(),
            (order, buyer) => new OrderStatusChangedToStockConfirmedIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid)));
    }

    public async Task<bool> SetStockRejectedAsync(int orderNumber, List<int> rejectedProductIds)
    {
        // Simulate a work time for rejecting the stock, outside of the transaction
        await Task.Delay(10000);
        return await InTransactionAsync(() => ChangeAsync(orderNumber, order => { order.SetCancelledStatusWhenStockIsRejected(rejectedProductIds); return true; }));
    }

    public async Task<bool> SetPaidAsync(int orderNumber)
    {
        // Simulate a work time for validating the payment, outside of the transaction
        await Task.Delay(10000);
        return await InTransactionAsync(() => ChangeAsync(
            orderNumber,
            order => order.SetPaidStatus(),
            (order, buyer) => new OrderStatusChangedToPaidIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid, StockOf(order))));
    }

    private Task<bool> CancelAsync(int orderNumber)
        => ChangeAsync(
            orderNumber,
            order => { order.SetCancelledStatus(); return true; },
            (order, buyer) => new OrderStatusChangedToCancelledIntegrationEvent(order.Id, order.OrderStatus, buyer.Name, buyer.IdentityGuid));

    /// <summary>
    /// Changes the order and, when the change was made, tells the others about it with the event the status asks for.
    /// </summary>
    private async Task<bool> ChangeAsync(int orderNumber, Func<Order, bool> change, Func<Order, Buyer, IntegrationEvent> toEvent = null)
    {
        var order = await orders.GetAsync(orderNumber);
        if (order == null)
        {
            return false;
        }

        if (change(order) && toEvent != null)
        {
            OrderingApiTrace.LogOrderStatusUpdated(logger, order.Id, order.OrderStatus);
            var buyer = await buyers.FindByIdAsync(order.BuyerId.Value);
            await integrationEvents.AddAndSaveEventAsync(toEvent(order, buyer));
        }

        return await unitOfWork.SaveEntitiesAsync();
    }

    private static List<OrderStockItem> StockOf(Order order)
        => [.. order.OrderItems.Select(item => new OrderStockItem(item.ProductId, item.Units))];

    /// <summary>
    /// The command is valid before anything is written. The request is recorded in the transaction of the work: when the
    /// work throws, the request goes with it and the same id can be sent again. A request that was made before is answered
    /// as done, the work is not repeated.
    /// </summary>
    private async Task<bool> RunOnceAsync<TCommand>(TCommand command, Guid requestId, Func<Task<bool>> work)
    {
        await ValidateAsync(command);

        return await InTransactionAsync(async () =>
        {
            if (await requests.ExistAsync(requestId) || !await requests.TryCreateRequestForCommandAsync<TCommand>(requestId))
            {
                return true;
            }

            return await work();
        });
    }

    private async Task ValidateAsync<TCommand>(TCommand command)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in services.GetServices<IValidator<TCommand>>())
        {
            failures.AddRange((await validator.ValidateAsync(command)).Errors.Where(error => error != null));
        }

        if (failures.Count > 0)
        {
            logger.LogWarning("Validation errors - {CommandType} - Errors: {@ValidationErrors}", typeof(TCommand).Name, failures);
            throw new OrderingDomainException(
                $"Command Validation Errors for type {typeof(TCommand).Name}", new ValidationException("Validation exception", failures));
        }
    }

    // The transaction of the caller, when there is one, is the one that counts
    private async Task<bool> InTransactionAsync(Func<Task<bool>> work)
    {
        if (unitOfWork.HasActiveTransaction)
        {
            return await work();
        }

        var result = false;
        var strategy = unitOfWork.Context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync();
            result = await work();
            await unitOfWork.CommitTransactionAsync(transaction);

            await integrationEvents.PublishEventsThroughEventBusAsync(transaction.TransactionId);
        });

        return result;
    }
}
