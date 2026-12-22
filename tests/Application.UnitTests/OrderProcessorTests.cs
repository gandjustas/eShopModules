using eShop.Contracts.Ordering;
using eShop.OrderProcessor;
using eShop.OrderProcessor.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace eShop.Application.UnitTests;

[TestClass]
public class OrderProcessorTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task StartsTheFulfilmentOfEveryEligibleOrder()
    {
        var ordering = Substitute.For<IOrderingService>();
        ordering.GetOrdersAfterGracePeriodAsync(TimeSpan.FromMinutes(1))
            .Returns(Task.FromResult<IReadOnlyList<int>>([12, 34]));
        var service = CreateService(ordering);

        await service.CheckConfirmedGracePeriodOrders(TestContext.CancellationToken);

        await ordering.Received(1).StartFulfilmentAsync(12);
        await ordering.Received(1).StartFulfilmentAsync(34);
    }

    [TestMethod]
    public async Task AnOrderThatFailsDoesNotStopTheOnesAfterIt()
    {
        var ordering = Substitute.For<IOrderingService>();
        ordering.GetOrdersAfterGracePeriodAsync(Arg.Any<TimeSpan>())
            .Returns(Task.FromResult<IReadOnlyList<int>>([12, 34]));
        ordering.StartFulfilmentAsync(12).Returns(Task.FromException<bool>(new InvalidOperationException("The payment is down")));
        var service = CreateService(ordering);

        await service.CheckConfirmedGracePeriodOrders(TestContext.CancellationToken);

        await ordering.Received(1).StartFulfilmentAsync(34);
    }

    [TestMethod]
    public async Task AFailingLookupStartsNothingAndDoesNotThrow()
    {
        var ordering = Substitute.For<IOrderingService>();
        ordering.GetOrdersAfterGracePeriodAsync(Arg.Any<TimeSpan>())
            .Returns(Task.FromException<IReadOnlyList<int>>(new InvalidOperationException("The database is down")));
        var service = CreateService(ordering);

        await service.CheckConfirmedGracePeriodOrders(TestContext.CancellationToken);

        await ordering.DidNotReceiveWithAnyArgs().StartFulfilmentAsync(default);
    }

    private static GracePeriodManagerService CreateService(IOrderingService ordering)
        => new(
            Options.Create(new BackgroundTaskOptions { GracePeriod = TimeSpan.FromMinutes(1), CheckInterval = TimeSpan.FromSeconds(30) }),
            ordering,
            NullLogger<GracePeriodManagerService>.Instance);
}
