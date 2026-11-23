using System.Data;
using eShop.Contracts.Basket;
using eShop.Contracts.Catalog;
using eShop.Contracts.Ordering;
using eShop.Contracts.Payment;
using eShop.Contracts.Webhooks;
using Order = eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order;
using eShop.Ordering.API.Extensions;

namespace eShop.Ordering.API.Application.Commands;

/// <summary>
/// What the handlers and the behaviors of the pipeline did, in one place: validate the command, open the
/// transaction, remember the request id, change the order, commit, and only then send the events.
/// What the order needs from the others (the stock, the payment) is asked for in the same transaction.
/// </summary>
internal class OrderCommands(
    DbContext context,
    IStockService stock,
    IBasketService baskets,
    IEnumerable<IOrderStatusListener> listeners,
    IPaymentService payments,
    IWebhookEvents webhooks,
    IRequestManager requests,
    IServiceProvider services,
    ILogger<OrderCommands> logger) : IOrderCommands
{
    // What is done once the transaction is committed: the others are told, and a failure there does not undo the order
    private readonly List<Func<Task>> _afterCommit = [];

    public Task<bool> CreateOrderAsync(CreateOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, async () =>
        {
            // The children of the order are added through the aggregate root, so its invariants hold
            var address = new Address(command.Street, command.City, command.State, command.Country, command.ZipCode);
            var order = new Order(address);

            foreach (var item in command.OrderItems)
            {
                order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, item.PictureUrl, item.Units);
            }

            await TakeStockAsync(order);
            context.Orders.Add(order);

            // The orders of a new buyer that arrive together would all find no buyer and all insert one
            await LockBuyerAsync(command.UserId);
            var buyer = await context.Buyers
                .Include(b => b.PaymentMethods)
                .SingleOrDefaultAsync(b => b.IdentityGuid == command.UserId);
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
                context.Buyers.Add(buyer);
            }

            // The keys of the order, the buyer and the card are known once they are saved, and the order points at the other two
            await context.SaveChangesAsync();
            order.SetPaymentMethodVerified(buyer.Id, payment.Id);
            await context.SaveChangesAsync();

            // The basket is in Redis, it is emptied once the order is certain
            AfterCommit(() => baskets.DeleteBasketAsync(command.UserId));
            Notify(buyer.IdentityGuid);
            OrderingApiTrace.LogOrderBuyerAndPaymentValidatedOrUpdated(logger, buyer.Id, order.Id);
            return true;
        });

    public Task<bool> CancelOrderAsync(CancelOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, async () =>
        {
            var order = await FindOrderAsync(command.OrderNumber);
            return order != null && await CancelAsync(order);
        });

    public Task<bool> ShipOrderAsync(ShipOrderCommand command, Guid requestId)
        => RunOnceAsync(command, requestId, async () =>
        {
            var order = await FindOrderAsync(command.OrderNumber);
            if (order == null)
            {
                return false;
            }

            order.SetShippedStatus();
            await TellAsync(order, (order, buyer) => webhooks.EnqueueAsync(
                WebhookTypes.OrderShipped,
                new { OrderId = order.Id, OrderStatus = order.OrderStatus.ToString(), BuyerName = buyer.Name }));
            await context.SaveChangesAsync();
            return true;
        });

    public Task<OrderDraftDTO> CreateOrderDraftAsync(CreateOrderDraftCommand command)
    {
        var order = Order.NewDraft();
        foreach (var item in command.Items.Select(i => i.ToOrderItemDTO()))
        {
            order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Discount, item.PictureUrl, item.Units);
        }

        return Task.FromResult(OrderDraftDTO.FromOrder(order));
    }

    public Task<bool> StartFulfilmentAsync(int orderNumber)
        => InTransactionAsync(async () =>
        {
            var order = await FindOrderAsync(orderNumber);
            if (order == null || order.OrderStatus != OrderStatus.Submitted)
            {
                return false;
            }

            // The stock was taken when the order was made: what is left is the payment. When it fails the order is
            // cancelled and gives the stock back, in the same transaction
            if (!await payments.PayAsync(order.Id))
            {
                return await CancelAsync(order);
            }

            order.SetPaidStatus();
            await TellAsync(order, (order, buyer) => webhooks.EnqueueAsync(
                WebhookTypes.OrderPaid,
                new { OrderId = order.Id, OrderStatus = order.OrderStatus.ToString() }));
            await context.SaveChangesAsync();
            return true;
        });

    // The order that cannot be taken in full is not made: the exception rolls the transaction back, the request with it
    private async Task TakeStockAsync(Order order)
    {
        try
        {
            await stock.TakeAsync(StockOf(order));
        }
        catch (NotEnoughStockException ex)
        {
            throw new OrderingDomainException(ex.Message, ex);
        }
    }

    private async Task<bool> CancelAsync(Order order)
    {
        order.SetCancelledStatus();
        await stock.ReturnAsync(StockOf(order));
        await TellAsync(order);
        await context.SaveChangesAsync();
        return true;
    }

    private Task<Order> FindOrderAsync(int orderNumber)
        => context.Orders.Include(o => o.OrderItems).SingleOrDefaultAsync(o => o.Id == orderNumber);

    /// <summary>
    /// Tells the others that the status of the order changed: what the status asks for (the hooks of the clients) is queued
    /// in the transaction, the buyer is told after the commit.
    /// </summary>
    private async Task TellAsync(Order order, Func<Order, Buyer, Task> inTransaction = null)
    {
        OrderingApiTrace.LogOrderStatusUpdated(logger, order.Id, order.OrderStatus);
        var buyer = await context.Buyers.SingleAsync(b => b.Id == order.BuyerId.Value);

        if (inTransaction != null)
        {
            await inTransaction(order, buyer);
        }

        Notify(buyer.IdentityGuid);
    }

    private void AfterCommit(Func<Task> action) => _afterCommit.Add(action);

    private void Notify(string buyerIdentity)
        => AfterCommit(async () =>
        {
            foreach (var listener in listeners)
            {
                await listener.OrderStatusChangedAsync(buyerIdentity);
            }
        });

    private async Task RunAfterCommitAsync()
    {
        var actions = _afterCommit.ToList();
        _afterCommit.Clear();

        foreach (var action in actions)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "What is done after the commit of the order failed, the order stays as it is");
            }
        }
    }

    // In the order of the products, so two orders with the same products wait for each other and do not deadlock
    private static List<StockItem> StockOf(Order order)
        => [.. order.OrderItems.OrderBy(item => item.ProductId).Select(item => new StockItem(item.ProductId, item.Units))];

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

    // The orders of a new buyer that arrive together would all find no buyer and all insert one: the later ones wait here
    // for the transaction of the first. The lock goes away with the commit or the rollback
    private Task LockBuyerAsync(string identity)
        => context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({identity}, 0))");

    // The transaction of the caller, when there is one, is the one that counts
    private async Task<bool> InTransactionAsync(Func<Task<bool>> work)
    {
        if (context.Database.CurrentTransaction != null)
        {
            return await work();
        }

        var result = false;
        var strategy = context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            // The work can run again when the strategy retries it
            _afterCommit.Clear();

            // A transaction that is disposed without the commit is rolled back
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            result = await work();
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        });

        await RunAfterCommitAsync();
        return result;
    }
}
