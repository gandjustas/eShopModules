using eShop.WebApp.Data;
using eShop.WebApp.Services.OrderStatus.IntegrationEvents;
using FusionModules;
using FusionModules.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Pgvector.EntityFrameworkCore;
using eShop.WebAppComponents.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.AI;
using Microsoft.IdentityModel.JsonWebTokens;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.AddAuthenticationServices();

        builder.AddRabbitMqEventBus("EventBus")
               .AddEventBusSubscriptions();

        builder.AddShopDatabase();

        // Application services
        builder.Services.AddScoped<BasketState>();
        builder.Services.AddScoped<LogOutService>();
        builder.Services.AddScoped<BasketService>();
        builder.Services.AddScoped<OrderingService>();
        builder.Services.AddSingleton<OrderStatusNotificationService>();
        builder.Services.AddSingleton<IProductImageUrlProvider, ProductImageUrlProvider>();
        builder.AddAIServices();
    }

    // The DbContext of the host: the modules take it as a plain DbContext, the model comes from their configurations
    private static void AddShopDatabase(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;

        // Retries are configured here instead of by Aspire because Aspire.Npgsql.EntityFrameworkCore.PostgreSQL 13.x
        // references NpgsqlExecutionStrategy, which was removed in Npgsql.EntityFrameworkCore.PostgreSQL 11.
        // The migrations cover every module the host references. A host that loads some of them (a test of one module)
        // builds a smaller model, which EF Core would take for pending changes
        var loaded = (builder.Configuration[WebHostDefaults.HostingStartupAssembliesKey] ?? "")
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var partial = !KnownModules.Names.All(loaded.Contains);

        services.AddDbContext<ShopContext>(options =>
        {
            options
                .UseNpgsql(builder.Configuration.GetConnectionString("shopdb"), npgsql =>
                {
                    npgsql.EnableRetryOnFailure();
                    npgsql.UseVector();
                })
                .UseModules(builder.Configuration);

            if (partial)
            {
                options.ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
            }
        });
        builder.EnrichNpgsqlDbContext<ShopContext>(settings => settings.DisableRetry = true);
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<ShopContext>());

        // Migrate once, then every module fills its own tables
        services.AddMigration<ShopContext>(async (_, sp) =>
        {
            foreach (var seeder in sp.GetServices<IModuleSeeder>())
            {
                await seeder.SeedAsync();
            }
        });
    }

    public static void AddEventBusSubscriptions(this IEventBusBuilder eventBus)
    {
        eventBus.AddSubscription<OrderStatusChangedToAwaitingValidationIntegrationEvent, OrderStatusChangedToAwaitingValidationIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStatusChangedToPaidIntegrationEvent, OrderStatusChangedToPaidIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStatusChangedToStockConfirmedIntegrationEvent, OrderStatusChangedToStockConfirmedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStatusChangedToShippedIntegrationEvent, OrderStatusChangedToShippedIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStatusChangedToCancelledIntegrationEvent, OrderStatusChangedToCancelledIntegrationEventHandler>();
        eventBus.AddSubscription<OrderStatusChangedToSubmittedIntegrationEvent, OrderStatusChangedToSubmittedIntegrationEventHandler>();
    }

    public static void AddAuthenticationServices(this IHostApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        var services = builder.Services;

        JsonWebTokenHandler.DefaultInboundClaimTypeMap.Remove("sub");

        var identityUrl = configuration.GetRequiredValue("IdentityUrl");
        var callBackUrl = configuration.GetRequiredValue("CallBackUrl");
        var sessionCookieLifetime = configuration.GetValue("SessionCookieLifetimeMinutes", 60);

        // Add Authentication services
        services.AddAuthorization();
        services.AddAuthentication(options =>
        {
            // In one host with Identity and the APIs: AddIdentity sets the specific defaults to Identity.Application, and
            // they win over DefaultScheme. Set here, after it: a request to an API authenticates as in its service, by its
            // Bearer token, and is answered 401; the storefront's by its cookie, challenged by OpenID Connect. Identity names
            // its own scheme; the modules' endpoints stay as their services mapped them.
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultAuthenticateScheme = AuthenticateScheme;
            options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = ChallengeScheme;
        })
        .AddPolicyScheme(AuthenticateScheme, "Bearer for the APIs, the cookie for the storefront", options =>
            options.ForwardDefaultSelector = context => IsApi(context.Request) ? JwtBearerDefaults.AuthenticationScheme : CookieAuthenticationDefaults.AuthenticationScheme)
        .AddPolicyScheme(ChallengeScheme, "Bearer for the APIs, OpenID Connect for the storefront", options =>
            options.ForwardDefaultSelector = context => IsApi(context.Request) ? JwtBearerDefaults.AuthenticationScheme : OpenIdConnectDefaults.AuthenticationScheme)
        .AddCookie(options => options.ExpireTimeSpan = TimeSpan.FromMinutes(sessionCookieLifetime))
        .AddOpenIdConnect(options =>
        {
            options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.Authority = identityUrl;
            options.SignedOutRedirectUri = callBackUrl;
            options.ClientId = "webapp";
            options.ClientSecret = "secret";
            options.ResponseType = "code";
            options.SaveTokens = true;
            options.GetClaimsFromUserInfoEndpoint = true;
            options.RequireHttpsMetadata = false;
            options.Scope.Add("openid");
            options.Scope.Add("profile");
            options.Scope.Add("orders");
            options.Scope.Add("basket");
        });

        // Blazor auth services
        services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();
        services.AddCascadingAuthenticationState();
    }

    private const string AuthenticateScheme = "eShop.Authenticate";
    private const string ChallengeScheme = "eShop.Challenge";

    // What a service of its own answered before join: the APIs (Catalog, Ordering, Webhooks) under /api, Basket's gRPC,
    // and any call that brings a Bearer token.
    private static bool IsApi(HttpRequest request) =>
        request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        || request.Path.StartsWithSegments("/api")
        || (request.ContentType?.StartsWith("application/grpc", StringComparison.OrdinalIgnoreCase) ?? false);

    private static void AddAIServices(this IHostApplicationBuilder builder)
    {
        ChatClientBuilder? chatClientBuilder = null;
        if (builder.Configuration["OllamaEnabled"] is string ollamaEnabled && bool.Parse(ollamaEnabled))
        {
            chatClientBuilder = builder.AddOllamaApiClient("chat")
                .AddChatClient();
        }
        else if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("chatModel")))
        {
            chatClientBuilder = builder.AddOpenAIClientFromConfiguration("chatModel")
                .AddChatClient();
        }

        chatClientBuilder?.UseFunctionInvocation();
    }

    public static async Task<string?> GetBuyerIdAsync(this AuthenticationStateProvider authenticationStateProvider)
    {
        var authState = await authenticationStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;
        return user.FindFirst("sub")?.Value;
    }

    public static async Task<string?> GetUserNameAsync(this AuthenticationStateProvider authenticationStateProvider)
    {
        var authState = await authenticationStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;
        return user.FindFirst("name")?.Value;
    }
}
