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
            var order = new Order(command.UserId, command.UserName, address, command.CardTypeId, command.CardNumber,
                command.CardSecurityNumber, command.CardHolderName, command.CardExpiration);

            foreach (var item in command.OrderItems)
            {
                order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, item.PictureUrl, item.Units);
            }

            orders.Add(order);
            return await unitOfWork.SaveEntitiesAsync();
        });

    public Task<bool> CancelOrderAsync(CancelOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, () => ChangeAsync(command.OrderNumber, order => order.SetCancelledStatus()));

    public Task<bool> ShipOrderAsync(ShipOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, () => ChangeAsync(command.OrderNumber, order => order.SetShippedStatus()));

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
        => InTransactionAsync(() => ChangeAsync(orderNumber, order => order.SetCancelledStatus()));

    public Task<bool> SetAwaitingValidationAsync(int orderNumber)
        => InTransactionAsync(() => ChangeAsync(orderNumber, order => order.SetAwaitingValidationStatus()));

    public async Task<bool> SetStockConfirmedAsync(int orderNumber)
    {
        // Simulate a work time for confirming the stock, outside of the transaction
        await Task.Delay(10000);
        return await InTransactionAsync(() => ChangeAsync(orderNumber, order => order.SetStockConfirmedStatus()));
    }

    public async Task<bool> SetStockRejectedAsync(int orderNumber, List<int> rejectedProductIds)
    {
        // Simulate a work time for rejecting the stock, outside of the transaction
        await Task.Delay(10000);
        return await InTransactionAsync(() => ChangeAsync(orderNumber, order => order.SetCancelledStatusWhenStockIsRejected(rejectedProductIds)));
    }

    public async Task<bool> SetPaidAsync(int orderNumber)
    {
        // Simulate a work time for validating the payment, outside of the transaction
        await Task.Delay(10000);
        return await InTransactionAsync(() => ChangeAsync(orderNumber, order => order.SetPaidStatus()));
    }

    private async Task<bool> ChangeAsync(int orderNumber, Action<Order> change)
    {
        var order = await orders.GetAsync(orderNumber);
        if (order == null)
        {
            return false;
        }

        change(order);
        return await unitOfWork.SaveEntitiesAsync();
    }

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
