using System.Collections.Concurrent;
using System.Threading;
using eShop.Contracts.Basket;
using eShop.Contracts.Ordering;
using eShop.Contracts.Payment;
using eShop.Contracts.Webhooks;
using eShop.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace eShop.Ordering.FunctionalTests;

public sealed class OrderingApiFixture : ShopApiFixture
{
    /// <summary>The payment of the tests: it goes through unless a test says it does not.</summary>
    public PaymentGate Payment { get; } = new();

    /// <summary>The basket of the tests: it remembers whose basket was emptied.</summary>
    public RecordingBasket Baskets { get; } = new();

    /// <summary>The storefront of the tests: it remembers which buyers were told that an order changed.</summary>
    public RecordingListener Listener { get; } = new();

    /// <summary>The webhooks of the tests: it remembers which hooks were queued.</summary>
    public RecordingWebhooks Webhooks { get; } = new();

    public OrderingApiFixture()
        : base("Ordering.API", "Catalog.API")
    {
    }

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.AddSingleton<IStartupFilter>(new AutoAuthorizeStartupFilter());
        services.AddSingleton<IPaymentService>(Payment);
        services.AddSingleton<IBasketService>(Baskets);
        services.AddSingleton<IOrderStatusListener>(Listener);
        services.AddSingleton<IWebhookEvents>(Webhooks);
        AcceptAnyAuthenticatedUserAsBearer(services);
    }

    public sealed class PaymentGate : IPaymentService
    {
        private int _calls;

        public bool Succeeds { get; set; } = true;

        /// <summary>The gateway does not answer: the payment throws.</summary>
        public bool Throws { get; set; }

        /// <summary>How long the payment takes: with time to spare, orders that are paid together meet in it.</summary>
        public TimeSpan Delay { get; set; } = TimeSpan.Zero;

        /// <summary>A payment that is held until the test lets it go.</summary>
        public Task Hold { get; set; }

        /// <summary>Released when a payment is asked for: a test waits on it to know the payment is under way.</summary>
        public SemaphoreSlim Asked { get; } = new(0);

        /// <summary>Forgets the payments that were asked for before: a test that waits for the next one starts here.</summary>
        public void ForgetWhatWasAsked()
        {
            while (Asked.Wait(0))
            {
            }
        }

        /// <summary>How many times the payment was asked for.</summary>
        public int Calls => Volatile.Read(ref _calls);

        /// <summary>The keys of the payments that were asked for.</summary>
        public ConcurrentQueue<string> Keys { get; } = new();

        public async Task<bool> PayAsync(int orderId, string idempotencyKey)
        {
            Interlocked.Increment(ref _calls);
            Keys.Enqueue(idempotencyKey);
            Asked.Release();

            if (Hold != null)
            {
                await Hold;
            }

            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay);
            }

            return Throws ? throw new InvalidOperationException("The gateway does not answer") : Succeeds;
        }
    }

    public sealed class RecordingBasket : IBasketService
    {
        public ConcurrentQueue<string> Emptied { get; } = new();

        public bool Fails { get; set; }

        public Task DeleteBasketAsync(string buyerId)
        {
            if (Fails)
            {
                throw new InvalidOperationException("Redis is down");
            }

            Emptied.Enqueue(buyerId);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyCollection<BasketQuantity>> GetBasketAsync(string buyerId) => throw new NotSupportedException();

        public Task UpdateBasketAsync(string buyerId, IReadOnlyCollection<BasketQuantity> items) => throw new NotSupportedException();

        public Task AddItemAsync(string buyerId, int productId, int quantity) => throw new NotSupportedException();
    }

    public sealed class RecordingWebhooks : IWebhookEvents
    {
        public ConcurrentQueue<(string Type, string Payload)> Queued { get; } = new();

        public bool Fails { get; set; }

        public Task EnqueueAsync(string hookType, object payload)
        {
            if (Fails)
            {
                throw new InvalidOperationException("The hooks cannot be queued");
            }

            Queued.Enqueue((hookType, System.Text.Json.JsonSerializer.Serialize(payload)));
            return Task.CompletedTask;
        }
    }

    public sealed class RecordingListener : IOrderStatusListener
    {
        public ConcurrentQueue<string> Told { get; } = new();

        public Task OrderStatusChangedAsync(string buyerIdentity)
        {
            Told.Enqueue(buyerIdentity);
            return Task.CompletedTask;
        }
    }

    private class AutoAuthorizeStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                builder.UseMiddleware<AutoAuthorizeMiddleware>();
                next(builder);
            };
        }
    }
}
