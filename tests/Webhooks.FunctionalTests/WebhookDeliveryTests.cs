using eShop.Contracts.Webhooks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace eShop.Webhooks.FunctionalTests;

// The queue of the hooks on PostgreSQL: what is queued with an event, and what the worker does with it
[Collection(WebhooksCollection.Name)]
public sealed class WebhookDeliveryTests(WebhooksApiFixture fixture) : IAsyncLifetime
{
    private CancellationToken Cancel => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        fixture.Sender.Reset();
        await InScopeAsync(context => context.Database.ExecuteSqlRawAsync("DELETE FROM webhooks.\"Deliveries\"; DELETE FROM webhooks.\"Subscriptions\"", Cancel));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task AnEventQueuesOneDeliveryForEveryClientSubscribedToItAndNoOtherOne()
    {
        await SubscribeAsync("https://paid-1.test/hook", WebhookType.OrderPaid);
        await SubscribeAsync("https://paid-2.test/hook", WebhookType.OrderPaid);
        await SubscribeAsync("https://shipped.test/hook", WebhookType.OrderShipped);

        await EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 7 });

        var deliveries = await DeliveriesAsync();
        Assert.Equal(["https://paid-1.test/hook", "https://paid-2.test/hook"], deliveries.Select(d => d.DestUrl).Order());
        Assert.All(deliveries, delivery =>
        {
            Assert.Equal(DeliveryStatus.Pending, delivery.Status);
            Assert.Equal(WebhookType.OrderPaid, delivery.Type);
            Assert.Equal(0, delivery.Attempts);
            // The hook is the WebhookData: its type, and the payload that is the event serialized
            Assert.Contains("\"Type\":\"OrderPaid\"", delivery.Payload);
            Assert.Contains("OrderId", delivery.Payload);
        });
    }

    [Fact]
    public async Task AnEventThatIsRolledBackLeavesNoDelivery()
    {
        await SubscribeAsync("https://paid.test/hook", WebhookType.OrderPaid);

        await Assert.ThrowsAsync<InvalidOperationException>(() => InScopeAsync(async (context, services) =>
        {
            await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var transaction = await context.Database.BeginTransactionAsync(Cancel);
                await services.GetRequiredService<IWebhookEvents>().EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 1 });
                await context.SaveChangesAsync(Cancel);
                throw new InvalidOperationException("The order fails after the hook was queued");
            });
            return 0;
        }));

        Assert.Empty(await DeliveriesAsync());
    }

    [Fact]
    public async Task ADeliveryTheClientTakesIsRecordedAsSentAndIsNotSentAgain()
    {
        await SubscribeAsync("https://paid.test/hook", WebhookType.OrderPaid);
        await EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 1 });

        Assert.Equal(1, await DeliverAsync());
        Assert.Equal(0, await DeliverAsync());

        var delivery = Assert.Single(await DeliveriesAsync());
        Assert.Equal(DeliveryStatus.Sent, delivery.Status);
        Assert.Equal(1, delivery.Attempts);
        Assert.NotNull(delivery.SentAt);
        Assert.Single(fixture.Sender.Calls);
    }

    [Fact]
    public async Task ADeliveryTheClientRefusesWaitsForAnotherTryAndIsGivenUpAfterTheLastOne()
    {
        await SubscribeAsync("https://down.test/hook", WebhookType.OrderPaid);
        await EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 1 });
        fixture.Sender.Answer = _ => Task.FromResult(false);

        Assert.Equal(1, await DeliverAsync());
        var first = Assert.Single(await DeliveriesAsync());
        Assert.Equal(DeliveryStatus.Pending, first.Status);
        Assert.Equal(1, first.Attempts);
        Assert.True(first.NextAttemptAt > DateTime.UtcNow, "The next try waits");
        Assert.NotNull(first.Error);

        // Not due yet: the worker leaves it alone
        Assert.Equal(0, await DeliverAsync());

        // Two more tries, and the last of them fails: MaxAttempts is 3
        await MakeDueAsync();
        Assert.Equal(1, await DeliverAsync());
        await MakeDueAsync();
        Assert.Equal(1, await DeliverAsync());

        var last = Assert.Single(await DeliveriesAsync());
        Assert.Equal(DeliveryStatus.Failed, last.Status);
        Assert.Equal(3, last.Attempts);

        await MakeDueAsync();
        Assert.Equal(0, await DeliverAsync());
        Assert.Equal(3, fixture.Sender.Calls.Count);
    }

    [Fact]
    public async Task ADeliveryThatFailedIsSentWhenTheClientIsBackAndKeepsItsTries()
    {
        await SubscribeAsync("https://flaky.test/hook", WebhookType.OrderPaid);
        await EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 1 });

        fixture.Sender.Answer = _ => throw new HttpRequestException("The client is down");
        Assert.Equal(1, await DeliverAsync());
        Assert.Equal(DeliveryStatus.Pending, Assert.Single(await DeliveriesAsync()).Status);

        fixture.Sender.Answer = _ => Task.FromResult(true);
        await MakeDueAsync();
        Assert.Equal(1, await DeliverAsync());

        var delivery = Assert.Single(await DeliveriesAsync());
        Assert.Equal(DeliveryStatus.Sent, delivery.Status);
        Assert.Equal(2, delivery.Attempts);
        Assert.Null(delivery.Error);
    }

    [Fact]
    public async Task TheHooksOfOneTypeAreSentAtOnceAndTheBatchWaitsForAllOfThem()
    {
        for (var client = 1; client <= 3; client++)
        {
            await SubscribeAsync($"https://client-{client}.test/hook", WebhookType.OrderPaid);
        }

        await EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 1 });

        // Each client answers only when all three are being sent: one after another they would wait for each other
        var started = 0;
        var allStarted = new TaskCompletionSource();
        fixture.Sender.Answer = async _ =>
        {
            if (Interlocked.Increment(ref started) == 3)
            {
                allStarted.SetResult();
            }

            await allStarted.Task.WaitAsync(TimeSpan.FromSeconds(10), Cancel);
            return true;
        };

        Assert.Equal(3, await DeliverAsync());

        Assert.All(await DeliveriesAsync(), delivery => Assert.Equal(DeliveryStatus.Sent, delivery.Status));
    }

    [Fact]
    public async Task WorkersThatRunAtTheSameTimeSendEveryDeliveryOnce()
    {
        for (var client = 1; client <= 10; client++)
        {
            await SubscribeAsync($"https://client-{client}.test/hook", WebhookType.OrderPaid);
        }

        await EnqueueAsync(WebhookTypes.OrderPaid, new { OrderId = 1 });

        var taken = await Task.WhenAll(DeliverAsync(), DeliverAsync(), DeliverAsync());

        Assert.Equal(10, taken.Sum());
        Assert.Equal(10, fixture.Sender.Calls.Distinct().Count());
        Assert.Equal(10, fixture.Sender.Calls.Count);
        Assert.All(await DeliveriesAsync(), delivery => Assert.Equal(DeliveryStatus.Sent, delivery.Status));
    }

    private Task<int> DeliverAsync()
        => fixture.Services.GetRequiredService<WebhookDeliveryService>().DeliverBatchAsync(Cancel);

    private Task SubscribeAsync(string url, WebhookType type)
        => InScopeAsync(async context =>
        {
            context.Set<WebhookSubscription>().Add(new WebhookSubscription { DestUrl = url, Type = type, UserId = "buyer", Date = DateTime.UtcNow, Token = "token" });
            await context.SaveChangesAsync(Cancel);
            return 0;
        });

    // Like Ordering does it: the hooks are queued by the scope of the event and saved with it
    private Task EnqueueAsync(string type, object payload)
        => InScopeAsync(async (context, services) =>
        {
            await services.GetRequiredService<IWebhookEvents>().EnqueueAsync(type, payload);
            await context.SaveChangesAsync(Cancel);
            return 0;
        });

    private Task<List<WebhookDelivery>> DeliveriesAsync()
        => InScopeAsync(context => context.Set<WebhookDelivery>().AsNoTracking().OrderBy(delivery => delivery.Id).ToListAsync(Cancel));

    private Task MakeDueAsync()
        => InScopeAsync(context => context.Database.ExecuteSqlRawAsync("UPDATE webhooks.\"Deliveries\" SET \"NextAttemptAt\" = now() - interval '1 second'", Cancel));

    private Task<T> InScopeAsync<T>(Func<DbContext, Task<T>> action) => InScopeAsync((context, _) => action(context));

    private async Task<T> InScopeAsync<T>(Func<DbContext, IServiceProvider, Task<T>> action)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<DbContext>(), scope.ServiceProvider);
    }
}
