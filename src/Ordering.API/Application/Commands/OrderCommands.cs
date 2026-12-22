using System.Data;
using eShop.Contracts.Basket;
using eShop.Contracts.Catalog;
using eShop.Contracts.Ordering;
using eShop.Contracts.Payment;
using eShop.Contracts.Webhooks;
using Microsoft.Extensions.Options;
using Order = eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order;
using eShop.Ordering.API.Extensions;

namespace eShop.Ordering.API.Application.Commands;

/// <summary>
/// The operations that change the orders. Each one validates what it is given, opens the transaction, remembers the
/// id of the request in it, changes the order, commits, and only then tells the others. What the order needs from the
/// others (the stock, the payment) is asked for in the same transaction. A request id is made once: the same id again
/// is answered as done.
/// </summary>
internal class OrderCommands(
    DbContext context,
    IStockService stock,
    IBasketService baskets,
    IEnumerable<IOrderStatusListener> listeners,
    IPaymentService payments,
    IWebhookEvents webhooks,
    IRequestManager requests,
    IValidator<CreateOrderRequest> createValidator,
    IOptions<FulfilmentOptions> fulfilment,
    ILogger<OrderCommands> logger)
{
    // What is done once the transaction is committed: the others are told, and a failure there does not undo the order
    private readonly List<Func<Task>> _afterCommit = [];

    public async Task CreateOrderAsync(CreateOrderRequest request, Guid requestId)
    {
        RequireRequestId(requestId);
        await ValidateAsync(request);

        // The number of the card is kept masked, the rest of it is of no use to the order
        var cardNumber = request.CardNumber[^4..].PadLeft(request.CardNumber.Length, 'X');

        await RunOnceAsync<CreateOrderRequest>(requestId, async () =>
        {
            // The children of the order are added through the aggregate root, so its invariants hold
            var address = new Address(request.Street, request.City, request.State, request.Country, request.ZipCode);
            var order = new Order(address);

            foreach (var item in request.Items)
            {
                order.AddOrderItem(item.ProductId, item.ProductName, item.UnitPrice, 0, null, item.Quantity);
            }

            await TakeStockAsync(order);
            context.Orders.Add(order);

            // The orders of a new buyer that arrive together would all find no buyer and all insert one
            await LockBuyerAsync(request.UserId);
            var buyer = await context.Buyers
                .Include(b => b.PaymentMethods)
                .SingleOrDefaultAsync(b => b.IdentityGuid == request.UserId);
            var buyerExisted = buyer is not null;
            buyer ??= new Buyer(request.UserId, request.UserName);

            var payment = buyer.VerifyOrAddPaymentMethod(
                request.CardTypeId,
                $"Payment Method on {DateTime.UtcNow}",
                cardNumber,
                request.CardSecurityNumber,
                request.CardHolderName,
                request.CardExpiration);

            if (!buyerExisted)
            {
                context.Buyers.Add(buyer);
            }

            // The keys of the order, the buyer and the card are known once they are saved, and the order points at the other two
            await context.SaveChangesAsync();
            order.SetPaymentMethodVerified(buyer.Id, payment.Id);
            await context.SaveChangesAsync();

            // The basket is in Redis, it is emptied once the order is certain
            AfterCommit(() => baskets.DeleteBasketAsync(request.UserId));
            Notify(buyer.IdentityGuid);
            OrderingApiTrace.LogOrderBuyerAndPaymentValidatedOrUpdated(logger, buyer.Id, order.Id);
            return true;
        });
    }

    /// <summary>Cancels the order. False when there is no such order.</summary>
    public Task<bool> CancelOrderAsync(int orderNumber, Guid requestId)
    {
        RequireRequestId(requestId);
        RequireOrderNumber(orderNumber);

        return RunOnceAsync<CancelOrderCommand>(requestId, async () =>
        {
            var order = await FindOrderAsync(orderNumber);
            return order != null && await CancelAsync(order);
        });
    }

    /// <summary>Ships the order. False when there is no such order.</summary>
    public Task<bool> ShipOrderAsync(int orderNumber, Guid requestId)
    {
        RequireRequestId(requestId);
        RequireOrderNumber(orderNumber);

        return RunOnceAsync<ShipOrderCommand>(requestId, async () =>
        {
            var order = await FindOrderAsync(orderNumber);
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
    }

    /// <summary>
    /// Pays an order that is submitted: it becomes paid, or cancelled with its stock given back when the payment fails.
    /// False when the order is not there, is not submitted any more, or is being paid by another worker.
    /// The gateway is asked outside of any transaction, so a slow gateway holds neither a connection nor a lock, in three steps:
    /// the order is taken (PaymentPending), the gateway is asked with a key that is the same for the order, and the answer is
    /// recorded. When the gateway does not answer, or the host stops before the answer is recorded, the order stays
    /// PaymentPending until its lease ends; a worker then takes it again and asks with the same key, which the gateway
    /// answers as the same payment.
    /// </summary>
    public async Task<bool> StartFulfilmentAsync(int orderNumber)
    {
        var taken = await InTransactionAsync(async () =>
        {
            await LockOrderAsync(orderNumber);
            var order = await FindOrderAsync(orderNumber);
            if (order == null || !order.StartPayment(DateTime.UtcNow, fulfilment.Value.PaymentLease))
            {
                return false;
            }

            await context.SaveChangesAsync();
            return true;
        });

        if (!taken)
        {
            return false;
        }

        var paid = await payments.PayAsync(orderNumber, $"order-{orderNumber}");

        // Another worker may have taken the order after the lease and recorded the payment: the order is read again
        context.ChangeTracker.Clear();
        return await InTransactionAsync(async () =>
        {
            await LockOrderAsync(orderNumber);
            var order = await FindOrderAsync(orderNumber);
            if (order == null || order.OrderStatus != OrderStatus.PaymentPending)
            {
                return false;
            }

            // The stock was taken when the order was made: when the payment failed the order is cancelled and gives it back
            if (!paid)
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
    }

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

    private static void RequireRequestId(Guid requestId)
    {
        if (requestId == Guid.Empty)
        {
            throw new OrderingDomainException("Empty GUID is not valid for request ID");
        }
    }

    private static void RequireOrderNumber(int orderNumber)
    {
        if (orderNumber == 0)
        {
            throw new OrderingDomainException("No orderId found");
        }
    }

    /// <summary>
    /// The request is recorded in the transaction of the work: when the work throws, the request goes with it and the
    /// same id can be sent again. A request that was made before is answered as done, the work is not repeated. The type
    /// only names what was asked in the record.
    /// </summary>
    private Task<bool> RunOnceAsync<TKind>(Guid requestId, Func<Task<bool>> work)
        => InTransactionAsync(async () =>
        {
            if (await requests.ExistAsync(requestId) || !await requests.TryCreateRequestForCommandAsync<TKind>(requestId))
            {
                return true;
            }

            return await work();
        });

    // The order is valid before anything is written. The errors are told without the values that were tried: the card is in them
    private async Task ValidateAsync(CreateOrderRequest request)
    {
        var result = await createValidator.ValidateAsync(request);
        if (result.IsValid)
        {
            return;
        }

        var errors = result.Errors.Where(error => error != null).ToList();
        logger.LogWarning("The order is not valid: {Errors}", string.Join("; ", errors.Select(error => $"{error.PropertyName}: {error.ErrorMessage}")));

        throw new OrderingDomainException(
            string.Join(Environment.NewLine, errors.Select(error => error.ErrorMessage)),
            new ValidationException("Validation exception", errors));
    }

    // The row of the order is held until the commit or the rollback: what reads the order after the lock sees what the
    // one before it saved
    private Task LockOrderAsync(int orderNumber)
        => context.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM ordering.orders WHERE \"Id\" = {orderNumber} FOR UPDATE");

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
