extern alias webapp;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using eShop.Tests.Shared;

using System.Collections.Concurrent;
using eShop.Contracts.Basket;
using eShop.Contracts.Ordering;
using eShop.Contracts.Payment;
using eShop.Contracts.Webhooks;
using eShop.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using FusionModules.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace eShop.Ordering.FunctionalTests;

public sealed class OrderingApiFixture : ModularWebApplicationFactory<webapp::Program>, IAsyncLifetime
{
    private readonly IHost _app;

    public IResourceBuilder<PostgresServerResource> Postgres { get; private set; }

    /// <summary>The payment of the tests: it goes through unless a test says it does not.</summary>
    public PaymentGate Payment { get; } = new();

    /// <summary>The basket of the tests: it remembers whose basket was emptied.</summary>
    public RecordingBasket Baskets { get; } = new();

    /// <summary>The storefront of the tests: it remembers which buyers were told that an order changed.</summary>
    public RecordingListener Listener { get; } = new();

    /// <summary>The webhooks of the tests: it remembers which hooks were queued.</summary>
    public RecordingWebhooks Webhooks { get; } = new();

    private string _postgresConnectionString;

    public OrderingApiFixture()
        : base(["Ordering.API", "Catalog.API"])
    {
        var options = new DistributedApplicationOptions { AssemblyName = typeof(OrderingApiFixture).Assembly.FullName, DisableDashboard = true };
        var appBuilder = DistributedApplication.CreateBuilder(options);
        // The migrations of the shared database create the vector extension of the catalog
        Postgres = appBuilder.AddPostgres("shopdb")
            .WithImage("ankane/pgvector")
            .WithImageTag("latest");
        _app = appBuilder.Build();
    }

    // The host is WebApp: it needs its own settings, the fake bus connection is never opened
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseSetting("IdentityUrl", "http://identity.test")
            .UseSetting("CallBackUrl", "http://identity.test")
            .UseSetting("Identity:Url", "http://identity.test")
            .UseSetting("ConnectionStrings:EventBus", "amqp://127.0.0.1:1")
            // The host has one module, so the storefront services that need the other modules cannot be built
            .UseDefaultServiceProvider(options => options.ValidateOnBuild = false);
        base.ConfigureWebHost(builder);
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string>
            {
                { $"ConnectionStrings:{Postgres.Resource.Name}", _postgresConnectionString },
                { "Identity:Url", "http://identity.test" }
            });
        });
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IStartupFilter>(new AutoAuthorizeStartupFilter());
            services.AddSingleton<IPaymentService>(Payment);
            services.AddSingleton<IBasketService>(Baskets);
            services.AddSingleton<IOrderStatusListener>(Listener);
            services.AddSingleton<IWebhookEvents>(Webhooks);
            // Политика Bearer проверяла бы токен схемой JwtBearer; тесту хватает пользователя, которого ставит middleware
            services.PostConfigure<AuthorizationOptions>(options =>
                options.AddPolicy(AuthenticationExtensions.BearerPolicy, policy => policy.RequireAuthenticatedUser()));
        });
        return base.CreateHost(builder);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _app.StopAsync();
        if (_app is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync().ConfigureAwait(false);
        }
        else
        {
            _app.Dispose();
        }
    }

    public async ValueTask InitializeAsync()
    {
        await _app.StartAsync();
        _postgresConnectionString = await Postgres.Resource.GetConnectionStringAsync();
    }

    public sealed class PaymentGate : IPaymentService
    {
        public bool Succeeds { get; set; } = true;

        public Task<bool> PayAsync(int orderId) => Task.FromResult(Succeeds);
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
