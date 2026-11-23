namespace eShop.Ordering.UnitTests.Application;

using eShop.Ordering.API.Application.IntegrationEvents;
using eShop.Ordering.API.Application.Validations;
using eShop.Ordering.Infrastructure;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;
using Microsoft.Extensions.DependencyInjection;

[TestClass]
public class OrderCommandsTest
{
    private readonly IOrderRepository _orders = Substitute.For<IOrderRepository>();
    private readonly IBuyerRepository _buyers = Substitute.For<IBuyerRepository>();
    private readonly IRequestManager _requests = Substitute.For<IRequestManager>();
    private readonly IOrderingIntegrationEventService _integrationEvents = Substitute.For<IOrderingIntegrationEventService>();
    private readonly OrderCommands _commands;

    public OrderCommandsTest()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddValidatorsFromAssemblyContaining<CancelOrderCommandValidator>(includeInternalTypes: true);
        var provider = services.BuildServiceProvider();

        // The tests below end before the transaction would be opened
        var unitOfWork = new OrderingUnitOfWork(Substitute.For<DbContext>());
        _commands = new OrderCommands(unitOfWork, _orders, _buyers, _requests, _integrationEvents, provider, Substitute.For<ILogger<OrderCommands>>());
    }

    [TestMethod]
    public async Task Create_order_that_is_not_valid_throws_the_errors_and_writes_nothing()
    {
        var command = new CreateOrderCommand(
            [], "user", "name", city: null, street: null, state: null, country: null, zipcode: null,
            cardNumber: "1234", cardHolderName: "XXX", cardExpiration: DateTime.UtcNow.AddYears(-1), cardSecurityNumber: "123", cardTypeId: 1);

        var exception = await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CreateOrderAsync(command, Guid.NewGuid()));

        var validation = Assert.IsInstanceOfType<ValidationException>(exception.InnerException);
        var invalid = validation.Errors.Select(error => error.PropertyName).ToList();
        Assert.Contains(nameof(CreateOrderCommand.City), invalid);
        Assert.Contains(nameof(CreateOrderCommand.CardExpiration), invalid);
        await _requests.DidNotReceiveWithAnyArgs().ExistAsync(default);
        await _requests.DidNotReceiveWithAnyArgs().TryCreateRequestForCommandAsync<CreateOrderCommand>(default);
        _orders.DidNotReceiveWithAnyArgs().Add(default);
        _buyers.DidNotReceiveWithAnyArgs().Add(default);
        await _integrationEvents.DidNotReceiveWithAnyArgs().AddAndSaveEventAsync(default);
    }

    [TestMethod]
    public async Task Cancel_order_without_a_number_throws_the_errors_and_does_not_look_at_the_request()
    {
        var exception = await Assert.ThrowsAsync<OrderingDomainException>(() => _commands.CancelOrderAsync(new CancelOrderCommand(0), Guid.NewGuid()));

        Assert.IsInstanceOfType<ValidationException>(exception.InnerException);
        await _requests.DidNotReceiveWithAnyArgs().ExistAsync(default);
        await _orders.DidNotReceiveWithAnyArgs().GetAsync(default);
    }

    [TestMethod]
    public async Task Draft_prices_the_items_and_keeps_nothing()
    {
        var items = new[]
        {
            new BasketItem { ProductId = 1, ProductName = "one", UnitPrice = 10, Quantity = 2 },
            new BasketItem { ProductId = 2, ProductName = "two", UnitPrice = 5, Quantity = 1 },
        };

        var draft = await _commands.CreateOrderDraftAsync(new CreateOrderDraftCommand("buyer", items));

        Assert.AreEqual(25m, draft.Total);
        Assert.HasCount(2, draft.OrderItems);
        _orders.DidNotReceiveWithAnyArgs().Add(default);
    }
}
