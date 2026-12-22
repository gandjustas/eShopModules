using eShop.Contracts.Ordering;
using eShop.EventBus.Abstractions;
using eShop.OrderProcessor;
using eShop.OrderProcessor.Events;
using eShop.OrderProcessor.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace eShop.Application.UnitTests;

[TestClass]
public class OrderProcessorTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task PublishesGracePeriodConfirmationForEveryEligibleOrder()
    {
        var ordering = Substitute.For<IOrderingService>();
        ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.FromMinutes(1))
            .Returns(Task.FromResult<IReadOnlyList<int>>([12, 34]));
        var eventBus = Substitute.For<IEventBus>();
        var service = CreateService(eventBus, ordering);

        await service.CheckConfirmedGracePeriodOrders(TestContext.CancellationToken);

        await eventBus.Received(1).PublishAsync(
            Arg.Is<GracePeriodConfirmedIntegrationEvent>(e => e.OrderId == 12));
        await eventBus.Received(1).PublishAsync(
            Arg.Is<GracePeriodConfirmedIntegrationEvent>(e => e.OrderId == 34));
    }

    [TestMethod]
    public async Task AFailingLookupPublishesNothingAndDoesNotThrow()
    {
        var ordering = Substitute.For<IOrderingService>();
        ordering.GetOrdersAfterGracePeriodAsync(Arg.Any<TimeSpan>())
            .Returns(Task.FromException<IReadOnlyList<int>>(new InvalidOperationException("The database is down")));
        var eventBus = Substitute.For<IEventBus>();
        var service = CreateService(eventBus, ordering);

        await service.CheckConfirmedGracePeriodOrders(TestContext.CancellationToken);

        await eventBus.DidNotReceiveWithAnyArgs().PublishAsync(default!);
    }

    private static GracePeriodManagerService CreateService(IEventBus eventBus, IOrderingService ordering)
        => new(
            Options.Create(new BackgroundTaskOptions { GracePeriodTime = 1, CheckUpdateTime = 30 }),
            eventBus,
            ordering,
            NullLogger<GracePeriodManagerService>.Instance);
}
