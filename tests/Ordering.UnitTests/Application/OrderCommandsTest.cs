namespace eShop.Ordering.UnitTests.Application;

using eShop.Contracts.Basket;
using eShop.Contracts.Catalog;
using eShop.Contracts.Ordering;
using eShop.Contracts.Payment;
using eShop.Contracts.Webhooks;
using eShop.Ordering.API.Application;
using eShop.Ordering.API.Application.Validations;
using FluentValidation;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;

// What OrderCommands refuses before it writes anything. The transaction, the stock and the payment need a database,
// the functional tests check them on PostgreSQL
[TestClass]
public class OrderCommandsTest
{
    private readonly DbContext _context = Substitute.For<DbContext>();
    private readonly IRequestManager _requests = Substitute.For<IRequestManager>();
    private readonly IWebhookEvents _webhooks = Substitute.For<IWebhookEvents>();
    private readonly IStockService _stock = Substitute.For<IStockService>();
    private readonly OrderCommands _commands;

    public OrderCommandsTest()
    {
        // The tests below end before the transaction would be opened: the context is not touched
        _commands = new OrderCommands(
            _context, _stock, Substitute.For<IBasketService>(), [], Substitute.For<IPaymentService>(), _webhooks, _requests,
            new CreateOrderRequestValidator(), Options.Create(new FulfilmentOptions()), Substitute.For<ILogger<OrderCommands>>());
    }

    [TestMethod]
    public async Task Create_order_that_is_not_valid_throws_the_errors_and_writes_nothing()
    {
        var request = ValidRequest() with { City = null, CardExpiration = DateTime.UtcNow.AddYears(-1) };

        var exception = await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CreateOrderAsync(request, Guid.NewGuid()));

        var validation = Assert.IsInstanceOfType<ValidationException>(exception.InnerException);
        var invalid = validation.Errors.Select(error => error.PropertyName).ToList();
        Assert.Contains(nameof(CreateOrderRequest.City), invalid);
        Assert.Contains(nameof(CreateOrderRequest.CardExpiration), invalid);
        Assert.Contains("expiration", exception.Message, StringComparison.OrdinalIgnoreCase);
        await AssertNothingWasDone();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("123")]
    public async Task Create_order_with_a_card_number_that_is_missing_or_too_short_is_not_valid(string cardNumber)
    {
        var request = ValidRequest() with { CardNumber = cardNumber };

        var exception = await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CreateOrderAsync(request, Guid.NewGuid()));

        Assert.IsInstanceOfType<ValidationException>(exception.InnerException);
        await AssertNothingWasDone();
    }

    [TestMethod]
    public async Task Create_order_without_items_is_not_valid()
    {
        var request = ValidRequest() with { Items = [] };

        var exception = await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CreateOrderAsync(request, Guid.NewGuid()));

        Assert.Contains("No order items found", exception.Message);
        await AssertNothingWasDone();
    }

    [TestMethod]
    public async Task Orders_without_a_request_id_are_refused()
    {
        await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CreateOrderAsync(ValidRequest(), Guid.Empty));
        await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CancelOrderAsync(1, Guid.Empty));
        await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.ShipOrderAsync(1, Guid.Empty));
        await AssertNothingWasDone();
    }

    [TestMethod]
    public async Task Cancel_and_ship_without_a_number_are_refused_and_do_not_look_at_the_request()
    {
        await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CancelOrderAsync(0, Guid.NewGuid()));
        await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.ShipOrderAsync(0, Guid.NewGuid()));
        await AssertNothingWasDone();
    }

    private async Task AssertNothingWasDone()
    {
        Assert.IsEmpty(_context.ReceivedCalls());
        await _requests.DidNotReceiveWithAnyArgs().ExistAsync(default);
        await _requests.DidNotReceiveWithAnyArgs().TryCreateRequestForCommandAsync<CreateOrderRequest>(default);
        await _stock.DidNotReceiveWithAnyArgs().TakeAsync(default!);
        await _webhooks.DidNotReceiveWithAnyArgs().EnqueueAsync(default!, default!);
    }

    private static CreateOrderRequest ValidRequest()
        => new("buyer", "name", "Redmond", "street", "WA", "US", "98052", "4111111111111111", "holder",
            DateTime.UtcNow.AddYears(1), "123", 1, null, [new OrderItem(1, "item", 10, 1)]);
}
