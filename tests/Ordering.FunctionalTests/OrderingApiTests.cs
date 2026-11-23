extern alias webapp;

using System.Net;
using System.Text;
using System.Text.Json;
using Asp.Versioning;
using Asp.Versioning.Http;
using eShop.Contracts.Ordering;
using eShop.Ordering.API.Application.Commands;
using eShop.Ordering.API.Application.Queries;
using eShop.Ordering.Infrastructure.Idempotency;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace eShop.Ordering.FunctionalTests;

public sealed class OrderingApiTests : IClassFixture<OrderingApiFixture>
{
    private readonly OrderingApiFixture _fixture;
    private readonly WebApplicationFactory<webapp::Program> _webApplicationFactory;
    private readonly HttpClient _httpClient;

    public OrderingApiTests(OrderingApiFixture fixture)
    {
        var handler = new ApiVersionHandler(new QueryStringApiVersionWriter(), new ApiVersion(1.0));

        _fixture = fixture;
        _webApplicationFactory = fixture;
        _httpClient = _webApplicationFactory.CreateDefaultClient(handler);
    }

    [Fact]
    public async Task GetAllStoredOrdersWorks()
    {
        // Act
        var response = await _httpClient.GetAsync("api/orders", TestContext.Current.CancellationToken);
        var s = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CancelWithEmptyGuidFails()
    {
        // Act
        var content = new StringContent(BuildOrder(), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", Guid.Empty.ToString() } }
        };
        var response = await _httpClient.PutAsync("/api/orders/cancel", content, TestContext.Current.CancellationToken);
        var s = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CancelNonExistentOrderFails()
    {
        // Act
        var content = new StringContent(BuildOrder(), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", Guid.NewGuid().ToString() } }
        };
        var response = await _httpClient.PutAsync("api/orders/cancel", content, TestContext.Current.CancellationToken);
        var s = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task ShipWithEmptyGuidFails()
    {
        // Act
        var content = new StringContent(BuildOrder(), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", Guid.Empty.ToString() } }
        };
        var response = await _httpClient.PutAsync("api/orders/ship", content, TestContext.Current.CancellationToken);
        var s = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ShipNonExistentOrderFails()
    {
        // Act
        var content = new StringContent(BuildOrder(), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", Guid.NewGuid().ToString() } }
        };
        var response = await _httpClient.PutAsync("api/orders/ship", content, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task GetAllOrdersCardType()
    {
        // Act 1
        var response = await _httpClient.GetAsync("api/orders/cardtypes", TestContext.Current.CancellationToken);
        var s = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetStoredOrdersWithOrderId()
    {
        // Act
        var response = await _httpClient.GetAsync("api/orders/999999", TestContext.Current.CancellationToken);
        var responseStatus = response.StatusCode;

        // Assert
        Assert.Equal("NotFound", responseStatus.ToString());
    }

    [Fact]
    public async Task AddNewEmptyOrder()
    {
        // Act
        var content = new StringContent(JsonSerializer.Serialize(new Order()), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", Guid.Empty.ToString() } }
        };
        var response = await _httpClient.PostAsync("api/orders", content, TestContext.Current.CancellationToken);
        var s = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddNewOrder()
    {
        // Act
        var OrderRequest = ValidOrderRequest(new OrderItem(12, "Test", 10, 1));
        var response = await PostOrderAsync(OrderRequest, Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AddNewOrderWithAnExpiredCardIsABadRequestAndCreatesNothing()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);

        var response = await PostOrderAsync(ValidOrderRequest() with { CardExpiration = DateTime.UtcNow.AddYears(-1) }, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("expiration", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before.Count, (await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Count);
    }

    [Fact]
    public async Task AddNewOrderWithoutAnAddressIsABadRequestAndCreatesNothing()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);

        var response = await PostOrderAsync(ValidOrderRequest() with { City = null, Street = null }, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("City", body);
        Assert.Contains("Street", body);
        Assert.Equal(before.Count, (await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Count);
    }

    [Fact]
    public async Task AFailedRequestIsNotRememberedSoTheSameIdCanBeSentAgainWithValidData()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var requestId = Guid.NewGuid();

        var invalid = await PostOrderAsync(ValidOrderRequest() with { CardExpiration = DateTime.UtcNow.AddYears(-1) }, requestId);
        var valid = await PostOrderAsync(ValidOrderRequest(), requestId);

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal(before.Count + 1, (await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Count);
    }

    [Fact]
    public async Task ShippingAnOrderThatCannotBeShippedIsABadRequestAndLeavesNothing()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));

        // A submitted order has not been paid, so it cannot be shipped
        var requestId = Guid.NewGuid();
        var response = await PutOrderCommandAsync("api/orders/ship", orderNumber, requestId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("from Submitted to Shipped", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.False(await RequestWasRecordedAsync(requestId));
        Assert.Contains(orderNumber, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero));
    }

    [Fact]
    public async Task RequestsWithOneIdAtTheSameTimeMakeOneOrder()
    {
        const int requests = 5;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var requestId = Guid.NewGuid();
        var request = ValidOrderRequest() with { UserId = Guid.NewGuid().ToString() };
        var go = new TaskCompletionSource();

        var posts = Enumerable.Range(0, requests)
            .Select(_ => Task.Run(async () =>
            {
                await go.Task;
                return await PostOrderAsync(request, requestId);
            }))
            .ToList();
        go.SetResult();
        var responses = await Task.WhenAll(posts);

        // The ones that lost are told the same as a repeated request is: it is done
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
    }

    [Fact]
    public async Task TheBuyerAndTheCardOfAnOrderAreKeptAndTheNextOrderOfTheBuyerReusesThem()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var user = Guid.NewGuid().ToString();
        // A whole day, so it is the same after the trip through the database
        var request = ValidOrderRequest() with { UserId = user, CardExpiration = DateTime.UtcNow.Date.AddYears(1) };

        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(request, Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(request, Guid.NewGuid())).StatusCode);
        var created = (await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before).ToList();
        Assert.Equal(2, created.Count);

        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var buyer = await context.Set<eShop.Ordering.Domain.AggregatesModel.BuyerAggregate.Buyer>()
            .Include(b => b.PaymentMethods)
            .SingleAsync(b => b.IdentityGuid == user, TestContext.Current.CancellationToken);
        var payment = Assert.Single(buyer.PaymentMethods);
        var orders = await context.Set<eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order>()
            .Where(o => created.Contains(o.Id))
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.All(orders, order =>
        {
            Assert.Equal(buyer.Id, order.BuyerId);
            Assert.Equal(payment.Id, order.PaymentId);
        });
    }

    [Fact]
    public async Task AnOrderTakesItsStockAndTheCancelOfItGivesTheStockBack()
    {
        const int product = 14;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var stock = await StockOfAsync(product);

        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(Item(product, quantity: 3)), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.Equal(stock - 3, await StockOfAsync(product));

        var cancel = await PutOrderCommandAsync("api/orders/cancel", orderNumber, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        Assert.Equal(stock, await StockOfAsync(product));
        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Cancelled, await StatusOfAsync(orderNumber));
    }

    [Fact]
    public async Task AnOrderForMoreThanThereIsInStockIsABadRequestAndTakesAndCreatesNothing()
    {
        const int product = 15;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var stock = await StockOfAsync(product);
        var requestId = Guid.NewGuid();

        var response = await PostOrderAsync(ValidOrderRequest(Item(product, quantity: stock + 1)), requestId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("not enough stock", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(stock, await StockOfAsync(product));
        Assert.Empty((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.False(await RequestWasRecordedAsync(requestId));
    }

    [Fact]
    public async Task TwoOrdersForTheLastUnitMakeOneOrderAndTheOtherIsABadRequest()
    {
        const int product = 16;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        await SetStockAsync(product, 1);
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var go = new TaskCompletionSource();

        var posts = Enumerable.Range(0, 2)
            .Select(_ => Task.Run(async () =>
            {
                await go.Task;
                return await PostOrderAsync(ValidOrderRequest(Item(product, quantity: 1)) with { UserId = Guid.NewGuid().ToString() }, Guid.NewGuid());
            }))
            .ToList();
        go.SetResult();
        var responses = await Task.WhenAll(posts);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.BadRequest], responses.Select(response => response.StatusCode).Order());
        Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.Equal(0, await StockOfAsync(product));
    }

    [Fact]
    public async Task TheFulfilmentOfASubmittedOrderPaysItOnceAndKeepsTheStockTaken()
    {
        const int product = 17;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var stock = await StockOfAsync(product);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(Item(product, quantity: 2)), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));

        Assert.True(await ordering.StartFulfilmentAsync(orderNumber));

        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Paid, await StatusOfAsync(orderNumber));
        Assert.Equal(stock - 2, await StockOfAsync(product));
        Assert.False(await ordering.StartFulfilmentAsync(orderNumber));
        Assert.DoesNotContain(orderNumber, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero));
    }

    [Fact]
    public async Task TheFulfilmentOfAnOrderWhoseCardIsDeclinedCancelsItAndGivesTheStockBack()
    {
        const int product = 18;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var stock = await StockOfAsync(product);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(Item(product, quantity: 2)), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));

        _fixture.Payment.Succeeds = false;
        try
        {
            Assert.True(await ordering.StartFulfilmentAsync(orderNumber));
        }
        finally
        {
            _fixture.Payment.Succeeds = true;
        }

        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Cancelled, await StatusOfAsync(orderNumber));
        Assert.Equal(stock, await StockOfAsync(product));
    }

    [Fact]
    public async Task AfterTheCommitTheBasketOfTheBuyerIsEmptiedAndTheBuyerIsTold()
    {
        var user = Guid.NewGuid().ToString();

        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest() with { UserId = user }, Guid.NewGuid())).StatusCode);

        Assert.Contains(user, _fixture.Baskets.Emptied);
        Assert.Contains(user, _fixture.Listener.Told);
    }

    [Fact]
    public async Task AnOrderThatIsNotMadeLeavesTheBasketAndTellsNoOne()
    {
        var user = Guid.NewGuid().ToString();

        var response = await PostOrderAsync(ValidOrderRequest() with { UserId = user, CardExpiration = DateTime.UtcNow.AddYears(-1) }, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(user, _fixture.Baskets.Emptied);
        Assert.DoesNotContain(user, _fixture.Listener.Told);
    }

    [Fact]
    public async Task AFailingBasketDoesNotUndoTheOrder()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var user = Guid.NewGuid().ToString();

        _fixture.Baskets.Fails = true;
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest() with { UserId = user }, Guid.NewGuid())).StatusCode);
        }
        finally
        {
            _fixture.Baskets.Fails = false;
        }

        Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.DoesNotContain(user, _fixture.Baskets.Emptied);
        // The buyer is told all the same
        Assert.Contains(user, _fixture.Listener.Told);
    }

    [Fact]
    public async Task TheBuyerIsToldAgainWhenTheOrderIsPaid()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var user = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest() with { UserId = user }, Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.Equal(1, _fixture.Listener.Told.Count(told => told == user));

        Assert.True(await ordering.StartFulfilmentAsync(orderNumber));

        Assert.Equal(2, _fixture.Listener.Told.Count(told => told == user));
    }

    [Fact]
    public async Task ThePaymentOfAnOrderQueuesTheOrderPaidHookAndTheShipmentTheOrderShippedHook()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.DoesNotContain(_fixture.Webhooks.Queued, hook => hook.Payload.Contains($"\"OrderId\":{orderNumber},"));

        Assert.True(await ordering.StartFulfilmentAsync(orderNumber));
        Assert.Contains(_fixture.Webhooks.Queued, hook => hook.Type == "OrderPaid" && hook.Payload.Contains($"\"OrderId\":{orderNumber},"));

        Assert.Equal(HttpStatusCode.OK, (await PutOrderCommandAsync("api/orders/ship", orderNumber, Guid.NewGuid())).StatusCode);
        Assert.Contains(_fixture.Webhooks.Queued, hook => hook.Type == "OrderShipped" && hook.Payload.Contains($"\"OrderId\":{orderNumber},"));
    }

    [Fact]
    public async Task AnOrderWhoseCardIsDeclinedQueuesNoPaidHook()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));

        _fixture.Payment.Succeeds = false;
        try
        {
            Assert.True(await ordering.StartFulfilmentAsync(orderNumber));
        }
        finally
        {
            _fixture.Payment.Succeeds = true;
        }

        Assert.DoesNotContain(_fixture.Webhooks.Queued, hook => hook.Payload.Contains($"\"OrderId\":{orderNumber},"));
    }

    [Fact]
    public async Task WhenTheHookCannotBeQueuedThePaymentIsRecordedByTheNextTry()
    {
        const int product = 19;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var stock = await StockOfAsync(product);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(Item(product, quantity: 1)), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));

        // The gateway took the money, the record of it fails: the order is not paid but waits for its payment to be recorded
        _fixture.Webhooks.Fails = true;
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => ordering.StartFulfilmentAsync(orderNumber));
        }
        finally
        {
            _fixture.Webhooks.Fails = false;
        }

        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.PaymentPending, await StatusOfAsync(orderNumber));
        Assert.Equal(stock - 1, await StockOfAsync(product));

        // The lease ends, a worker takes the order again and asks with the same key: the gateway answers the same payment
        await LetThePaymentLeaseEndAsync(orderNumber);
        Assert.Contains(orderNumber, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero));
        Assert.True(await ordering.StartFulfilmentAsync(orderNumber));
        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Paid, await StatusOfAsync(orderNumber));
        Assert.Equal(2, _fixture.Payment.Keys.Count(key => key == $"order-{orderNumber}"));
    }

    [Fact]
    public async Task WhileTheGatewayThinksTheOrderWaitsForItsPaymentAndNothingIsHeldInTheDatabase()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        var release = new TaskCompletionSource();
        Task<bool> fulfilment;

        _fixture.Payment.ForgetWhatWasAsked();
        _fixture.Payment.Hold = release.Task;
        try
        {
            fulfilment = ordering.StartFulfilmentAsync(orderNumber);
            await _fixture.Payment.Asked.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

            Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.PaymentPending, await StatusOfAsync(orderNumber));
            Assert.DoesNotContain(orderNumber, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero));
            await LockTheRowWithoutWaitingAsync(orderNumber);
        }
        finally
        {
            release.SetResult();
            _fixture.Payment.Hold = null;
        }

        Assert.True(await fulfilment);
        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Paid, await StatusOfAsync(orderNumber));
    }

    [Fact]
    public async Task AGatewayThatDoesNotAnswerLeavesTheOrderWaitingAndTheNextTryAsksWithTheSameKey()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));

        _fixture.Payment.Throws = true;
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => ordering.StartFulfilmentAsync(orderNumber));
        }
        finally
        {
            _fixture.Payment.Throws = false;
        }

        // It is not known whether the order was paid: it waits, and nobody takes it before the lease ends
        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.PaymentPending, await StatusOfAsync(orderNumber));
        Assert.False(await ordering.StartFulfilmentAsync(orderNumber));
        Assert.DoesNotContain(orderNumber, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero));

        await LetThePaymentLeaseEndAsync(orderNumber);
        Assert.Contains(orderNumber, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero));
        Assert.True(await ordering.StartFulfilmentAsync(orderNumber));

        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Paid, await StatusOfAsync(orderNumber));
        Assert.Equal([$"order-{orderNumber}", $"order-{orderNumber}"], _fixture.Payment.Keys.Where(key => key == $"order-{orderNumber}"));
    }

    [Fact]
    public async Task AMissingOrTooShortCardNumberIsABadRequestAndNotAFailure()
    {
        foreach (var cardNumber in new[] { null, "", "123" })
        {
            var response = await PostOrderAsync(ValidOrderRequest() with { CardNumber = cardNumber }, Guid.NewGuid());

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task TheBodyOfTheMobileClientCreatesTheOrder()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var user = Guid.NewGuid().ToString();
        var expiration = DateTime.UtcNow.AddYears(1).ToString("O");

        // The names are written the way ClientApp writes them, and the buyer is not given
        var body = "{\"userid\":\"" + user + "\",\"username\":\"mobile\",\"city\":\"Redmond\",\"street\":\"1 Main St\",\"state\":\"WA\","
            + "\"country\":\"US\",\"zipcode\":\"98052\",\"cardnumber\":\"4111111111111111\",\"cardholdername\":\"Mobile User\","
            + "\"cardexpiration\":\"" + expiration + "\",\"cardsecuritynumber\":\"123\",\"cardtypeid\":1,\"buyer\":null,"
            + "\"items\":[{\"productid\":12,\"productname\":\"Test\",\"unitprice\":10,\"quantity\":1}]}";
        var response = await _httpClient.PostAsync("api/orders", new StringContent(body, UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", Guid.NewGuid().ToString() } }
        }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
    }

    [Fact]
    public async Task TheOrdersOfTheOldStatusesAreSubmittedAndTheirStockIsTaken()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        var cancel = TestContext.Current.CancellationToken;

        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var item = await context.Database
            .SqlQuery<int>($"SELECT \"ProductId\" AS \"Value\" FROM ordering.\"orderItems\" WHERE \"OrderId\" = {orderNumber} ORDER BY \"ProductId\" LIMIT 1")
            .SingleAsync(cancel);
        var units = await context.Database
            .SqlQuery<int>($"SELECT SUM(\"Units\")::int AS \"Value\" FROM ordering.\"orderItems\" WHERE \"OrderId\" = {orderNumber} AND \"ProductId\" = {item}")
            .SingleAsync(cancel);

        var original = await StockAsync(context, item);

        // An order that was paid by the old flow waited as AwaitingValidation, another as StockConfirmed: the stock of the product
        // is enough for the first and is less than the order holds for the second
        await context.Database.ExecuteSqlAsync($"UPDATE ordering.orders SET \"OrderStatus\" = 'AwaitingValidation' WHERE \"Id\" = {orderNumber}", cancel);
        await context.Database.ExecuteSqlAsync($"UPDATE catalog.\"Catalog\" SET \"AvailableStock\" = {units + 5} WHERE \"Id\" = {item}", cancel);
        await RunLegacyStatusMigrationAsync(context);
        Assert.Equal(5, await StockAsync(context, item));
        Assert.Equal("Submitted", await StatusAsync(context, orderNumber));

        await context.Database.ExecuteSqlAsync($"UPDATE ordering.orders SET \"OrderStatus\" = 'StockConfirmed' WHERE \"Id\" = {orderNumber}", cancel);
        await context.Database.ExecuteSqlAsync($"UPDATE catalog.\"Catalog\" SET \"AvailableStock\" = 0 WHERE \"Id\" = {item}", cancel);
        await RunLegacyStatusMigrationAsync(context);
        Assert.Equal(0, await StockAsync(context, item));
        Assert.Equal("Submitted", await StatusAsync(context, orderNumber));

        // What is submitted already is left as it is
        await RunLegacyStatusMigrationAsync(context);
        Assert.Equal(0, await StockAsync(context, item));

        // The other tests take the stock of the same product
        await context.Database.ExecuteSqlAsync($"UPDATE catalog.\"Catalog\" SET \"AvailableStock\" = {original} WHERE \"Id\" = {item}", cancel);
        await context.Database.ExecuteSqlAsync($"UPDATE ordering.orders SET \"OrderStatus\" = 'Cancelled' WHERE \"Id\" = {orderNumber}", cancel);
    }

    private static async Task RunLegacyStatusMigrationAsync(DbContext context)
    {
        var migration = new webapp::eShop.WebApp.Data.Migrations._20261123181431_RemoveLegacyOrderStatuses();
        foreach (var operation in migration.UpOperations.OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.SqlOperation>())
        {
            await context.Database.ExecuteSqlRawAsync(operation.Sql, TestContext.Current.CancellationToken);
        }
    }

    private static Task<int> StockAsync(DbContext context, int product)
        => context.Database.SqlQuery<int>($"SELECT \"AvailableStock\" AS \"Value\" FROM catalog.\"Catalog\" WHERE \"Id\" = {product}").SingleAsync(TestContext.Current.CancellationToken);

    private static Task<string> StatusAsync(DbContext context, int orderNumber)
        => context.Database.SqlQuery<string>($"SELECT \"OrderStatus\" AS \"Value\" FROM ordering.orders WHERE \"Id\" = {orderNumber}").SingleAsync(TestContext.Current.CancellationToken);

    [Fact]
    public async Task OnlyTheLastFourDigitsOfTheCardAreKept()
    {
        var user = Guid.NewGuid().ToString();

        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest() with { UserId = user, CardNumber = "4111111111111234" }, Guid.NewGuid())).StatusCode);

        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var kept = await context.Database
            .SqlQuery<string>($"SELECT p.\"CardNumber\" AS \"Value\" FROM ordering.paymentmethods p JOIN ordering.buyers b ON b.\"Id\" = p.\"BuyerId\" WHERE b.\"IdentityGuid\" = {user}")
            .SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("XXXXXXXXXXXX1234", kept);
    }

    [Fact]
    public async Task CancellingAnOrderThatIsPaidIsABadRequestWithTheReason()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        Assert.True(await ordering.StartFulfilmentAsync(orderNumber));

        var response = await PutOrderCommandAsync("api/orders/cancel", orderNumber, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("from Paid to Cancelled", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnOrderRefusedInProcessThrowsWhatIsWrongWithIt()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var expired = ValidOrderRequest() with { CardExpiration = DateTime.UtcNow.AddYears(-1) };

        var exception = await Assert.ThrowsAsync<eShop.Ordering.Domain.Exceptions.OrderingDomainException>(() => ordering.CreateOrderAsync(expired, Guid.NewGuid()));

        Assert.Contains("expiration", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OrdersThatAreStartedTogetherAreFulfilledAndPaidOnce()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, (await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid())).StatusCode);
        var orderNumber = Assert.Single((await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Except(before));
        var calls = _fixture.Payment.Calls;
        var go = new TaskCompletionSource();

        // The payment takes a while, so every one of them is in it before any is done: the workers that look at
        // the same order, two instances or a slow look that overlaps the next
        _fixture.Payment.Delay = TimeSpan.FromMilliseconds(400);
        bool[] results;
        try
        {
            var starts = Enumerable.Range(0, 5)
                .Select(_ => Task.Run(async () =>
                {
                    await go.Task;
                    return await ordering.StartFulfilmentAsync(orderNumber);
                }))
                .ToList();
            go.SetResult();
            results = await Task.WhenAll(starts);
        }
        finally
        {
            _fixture.Payment.Delay = TimeSpan.Zero;
        }

        Assert.Single(results, started => started);
        Assert.Equal(calls + 1, _fixture.Payment.Calls);
        Assert.Equal(eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus.Paid, await StatusOfAsync(orderNumber));
    }

    [Fact]
    public async Task ConcurrentFirstOrdersOfANewBuyerAreAllCreatedWithASingleBuyer()
    {
        const int orders = 8;
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var buyer = Guid.NewGuid().ToString();
        var go = new TaskCompletionSource();

        // Every one of them looks for a buyer that does not exist yet
        var posts = Enumerable.Range(0, orders)
            .Select(_ => Task.Run(async () =>
            {
                await go.Task;
                return await PostOrderAsync(ValidOrderRequest() with { UserId = buyer }, Guid.NewGuid());
            }))
            .ToList();
        go.SetResult();
        var responses = await Task.WhenAll(posts);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(before.Count + orders, (await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero)).Count);
    }

    [Fact]
    public async Task Orders_after_the_grace_period_are_the_submitted_ones_that_have_waited_long_enough()
    {
        var ordering = _webApplicationFactory.Services.GetRequiredService<eShop.Contracts.Ordering.IOrderingService>();
        var before = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);

        var response = await PostOrderAsync(ValidOrderRequest(), Guid.NewGuid());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var after = await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.Zero);
        var created = Assert.Single(after.Except(before));

        // A new order has not waited an hour yet
        Assert.DoesNotContain(created, await ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.FromHours(1)));
    }

    // The payment started long ago and was never recorded
    private async Task LetThePaymentLeaseEndAsync(int orderNumber)
    {
        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        await context.Database.ExecuteSqlAsync($"UPDATE ordering.orders SET \"PaymentStartedAt\" = now() - interval '1 hour' WHERE \"Id\" = {orderNumber}", TestContext.Current.CancellationToken);
    }

    // Throws when a transaction holds the row of the order
    private async Task LockTheRowWithoutWaitingAsync(int orderNumber)
    {
        var cancel = TestContext.Current.CancellationToken;
        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(cancel);
            await context.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM ordering.orders WHERE \"Id\" = {orderNumber} FOR UPDATE NOWAIT", cancel);
            await transaction.RollbackAsync(cancel);
        });
    }

    private static OrderItem Item(int productId, int quantity) => new(productId, "Test", 10, quantity);

    private async Task<int> StockOfAsync(int productId)
    {
        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        return await context.Database.SqlQuery<int>($"SELECT \"AvailableStock\" AS \"Value\" FROM catalog.\"Catalog\" WHERE \"Id\" = {productId}")
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task SetStockAsync(int productId, int stock)
    {
        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        await context.Database.ExecuteSqlAsync($"UPDATE catalog.\"Catalog\" SET \"AvailableStock\" = {stock} WHERE \"Id\" = {productId}", TestContext.Current.CancellationToken);
    }

    private async Task<eShop.Ordering.Domain.AggregatesModel.OrderAggregate.OrderStatus> StatusOfAsync(int orderNumber)
    {
        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        return await context.Set<eShop.Ordering.Domain.AggregatesModel.OrderAggregate.Order>()
            .Where(order => order.Id == orderNumber)
            .Select(order => order.OrderStatus)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private static CreateOrderRequest ValidOrderRequest(OrderItem item = null)
        => new("1", "TestUser", "Redmond", "15703 NE 61st Ct", "WA", "U.S.", "98052", "XXXXXXXXXXXX0005", "Test User",
            DateTime.UtcNow.AddYears(1), "123", 1, null,
            [item ?? new OrderItem(12, "Test", 10, 1)]);

    private Task<HttpResponseMessage> PutOrderCommandAsync(string url, int orderNumber, Guid requestId)
        => _httpClient.PutAsync(url, new StringContent(JsonSerializer.Serialize(new { orderNumber }), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", requestId.ToString() } }
        }, TestContext.Current.CancellationToken);

    private async Task<bool> RequestWasRecordedAsync(Guid requestId)
    {
        using var scope = _webApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        return await context.Set<ClientRequest>().AnyAsync(request => request.Id == requestId, TestContext.Current.CancellationToken);
    }

    private Task<HttpResponseMessage> PostOrderAsync(CreateOrderRequest request, Guid requestId)
        => _httpClient.PostAsync("api/orders", new StringContent(JsonSerializer.Serialize(request), UTF8Encoding.UTF8, "application/json")
        {
            Headers = { { "x-requestid", requestId.ToString() } }
        }, TestContext.Current.CancellationToken);

    string BuildOrder()
    {
        var order = new
        {
            OrderNumber = "-1"
        };
        return JsonSerializer.Serialize(order);
    }
}
