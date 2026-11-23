// Заморожено: так выглядели девять сервисов до переезда в модули.
// Файл не правится при переезде: после него модуль обязан отдавать то же самое.
// Сгенерирован один раз из снимков, снятых с работающих сервисов.

namespace eShop.Topology.Tests;

/// <summary>Что отдаёт сервис: маршруты, подписки на события, службы, регистрации и таблицы.</summary>
public sealed record ServiceBaseline(
    string[] Routes,
    string[] Events,
    string[] Hosted,
    string[] Services,
    string[] Tables);

public static class Baseline
{
    public static readonly IReadOnlyDictionary<string, ServiceBaseline> Services =
        new Dictionary<string, ServiceBaseline>
        {
            ["Basket.API"] = new(
                [
                    "* /BasketApi.Basket/{unimplementedMethod:grpcunimplemented}",
                    "* /{unimplementedService}/{unimplementedMethod:grpcunimplemented}",
                    "POST /BasketApi.Basket/DeleteBasket",
                    "POST /BasketApi.Basket/GetBasket",
                    "POST /BasketApi.Basket/UpdateBasket",
                ],
                [
                    "OrderStartedIntegrationEvent",
                ],
                [
                    "factory x1",
                ],
                [
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Singleton eShop.Basket.API.Repositories.IBasketRepository -> eShop.Basket.API.Repositories.RedisBasketRepository",
                    "Transient [eShop.Basket.API.IntegrationEvents.EventHandling.Events.OrderStartedIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> eShop.Basket.API.IntegrationEvents.EventHandling.OrderStartedIntegrationEventHandler",
                ],
                [
                    "eventlog.IntegrationEventLog",
                ]),
            ["Catalog.API"] = new(
                [
                    "DELETE /api/catalog/items/{id:int}",
                    "GET /api/catalog/catalogbrands",
                    "GET /api/catalog/catalogtypes",
                    "GET /api/catalog/items",
                    "GET /api/catalog/items/by",
                    "GET /api/catalog/items/by/{name:minlength(1)}",
                    "GET /api/catalog/items/facets",
                    "GET /api/catalog/items/type/all/brand/{brandId:int?}",
                    "GET /api/catalog/items/type/{typeId}/brand/{brandId?}",
                    "GET /api/catalog/items/withsemanticrelevance",
                    "GET /api/catalog/items/withsemanticrelevance/{text:minlength(1)}",
                    "GET /api/catalog/items/{id:int}",
                    "GET /api/catalog/items/{id:int}/pic",
                    "GET /openapi/{documentName}.json",
                    "POST /api/catalog/items",
                    "PUT /api/catalog/items",
                    "PUT /api/catalog/items/{id:int}",
                ],
                [
                ],
                [
                    "factory x2",
                ],
                [
                    "Scoped eShop.Catalog.API.Services.ICatalogAI -> eShop.Catalog.API.Services.CatalogAI",
                    "Scoped eShop.ServiceDefaults.IModuleSeeder -> eShop.Catalog.API.Infrastructure.CatalogSeed",
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Transient eShop.Catalog.API.IntegrationEvents.ICatalogIntegrationEventService -> eShop.Catalog.API.IntegrationEvents.CatalogIntegrationEventService",
                ],
                [
                    "catalog.Catalog",
                    "catalog.CatalogBrand",
                    "catalog.CatalogType",
                    "eventlog.IntegrationEventLog",
                ]),
            ["Identity.API"] = new(
                [
                    "* /Consent/CreateScopeViewModel/{id?}",
                    "* /Device/CreateScopeViewModel/{id?}",
                    "* /Diagnostics/Index/{id?}",
                    "* /Home/Error/{id?}",
                    "* /Home/Index/{id?}",
                    "GET /Account/AccessDenied/{id?}",
                    "GET /Account/Login/{id?}",
                    "GET /Account/Logout/{id?}",
                    "GET /Consent/Index/{id?}",
                    "GET /Device/Index/{id?}",
                    "GET /External/Callback/{id?}",
                    "GET /External/Challenge/{id?}",
                    "GET /Grants/Index/{id?}",
                    "POST /Account/Login/{id?}",
                    "POST /Account/Logout/{id?}",
                    "POST /Consent/Index/{id?}",
                    "POST /Device/Callback/{id?}",
                    "POST /Device/UserCodeCapture/{id?}",
                    "POST /Grants/Revoke/{id?}",
                ],
                [],
                [
                    "factory x1",
                ],
                [
                    "Scoped eShop.ServiceDefaults.IModuleSeeder -> eShop.Identity.API.UsersSeed",
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Transient Duende.IdentityServer.Services.IProfileService -> eShop.Identity.API.Services.ProfileService",
                    "Transient eShop.Identity.API.Services.ILoginService`1[eShop.ServiceDefaults.ApplicationUser] -> eShop.Identity.API.Services.EFLoginService",
                    "Transient eShop.Identity.API.Services.IRedirectService -> eShop.Identity.API.Services.RedirectService",
                ],
                [
                    "eventlog.IntegrationEventLog",
                    "identity.AspNetRoleClaims",
                    "identity.AspNetRoles",
                    "identity.AspNetUserClaims",
                    "identity.AspNetUserLogins",
                    "identity.AspNetUserRoles",
                    "identity.AspNetUserTokens",
                    "identity.AspNetUsers",
                ]),
            ["OrderProcessor"] = new(
                [],
                [],
                [
                    "eShop.OrderProcessor.Services.GracePeriodManagerService",
                    "factory x1",
                ],
                [
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Singleton Microsoft.Extensions.Hosting.IHostedService -> eShop.OrderProcessor.Services.GracePeriodManagerService",
                ],
                [
                    "eventlog.IntegrationEventLog",
                ]),
            ["Ordering.API"] = new(
                [
                    "GET /api/orders/",
                    "GET /api/orders/cardtypes",
                    "GET /api/orders/{orderId:int}",
                    "GET /openapi/{documentName}.json",
                    "POST /api/orders/",
                    "POST /api/orders/draft",
                    "PUT /api/orders/cancel",
                    "PUT /api/orders/ship",
                ],
                [
                ],
                [
                    "factory x2",
                ],
                [
                    "Scoped FluentValidation.IValidator`1[eShop.Ordering.API.Application.Commands.CancelOrderCommand] -> eShop.Ordering.API.Application.Validations.CancelOrderCommandValidator",
                    "Scoped FluentValidation.IValidator`1[eShop.Ordering.API.Application.Commands.CreateOrderCommand] -> eShop.Ordering.API.Application.Validations.CreateOrderCommandValidator",
                    "Scoped FluentValidation.IValidator`1[eShop.Ordering.API.Application.Commands.ShipOrderCommand] -> eShop.Ordering.API.Application.Validations.ShipOrderCommandValidator",
                    "Scoped eShop.Ordering.API.Application.Queries.IOrderQueries -> eShop.Ordering.API.Application.Queries.OrderQueries",
                    "Scoped eShop.Ordering.API.Application.Validations.CancelOrderCommandValidator -> eShop.Ordering.API.Application.Validations.CancelOrderCommandValidator",
                    "Scoped eShop.Ordering.API.Application.Validations.CreateOrderCommandValidator -> eShop.Ordering.API.Application.Validations.CreateOrderCommandValidator",
                    "Scoped eShop.Ordering.API.Application.Validations.ShipOrderCommandValidator -> eShop.Ordering.API.Application.Validations.ShipOrderCommandValidator",
                    "Scoped eShop.ServiceDefaults.IModuleSeeder -> eShop.Ordering.API.Infrastructure.OrderingSeed",
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Transient eShop.Ordering.API.Application.IntegrationEvents.IOrderingIntegrationEventService -> eShop.Ordering.API.Application.IntegrationEvents.OrderingIntegrationEventService",
                    "Transient eShop.Ordering.API.Infrastructure.Services.IIdentityService -> eShop.Ordering.API.Infrastructure.Services.IdentityService",
                ],
                [
                    "eventlog.IntegrationEventLog",
                    "ordering.buyers",
                    "ordering.cardtypes",
                    "ordering.orderItems",
                    "ordering.orders",
                    "ordering.paymentmethods",
                    "ordering.requests",
                ]),
            ["PaymentProcessor"] = new(
                [],
                [
                ],
                [
                    "factory x1",
                ],
                [
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                ],
                [
                    "eventlog.IntegrationEventLog",
                ]),
            ["WebApp"] = new(
                [
                    "* /_blazor",
                    "* /_blazor/disconnect/",
                    "* /_blazor/initializers/",
                    "* /_blazor/negotiate",
                    "* /_blazor/refresh",
                    "GET /",
                    "GET /_framework/opaque-redirect",
                    "GET /cart",
                    "GET /checkout",
                    "GET /item/{itemId:int}",
                    "GET /openapi/{documentName}.json",
                    "GET /user/login",
                    "GET /user/logout",
                    "GET /user/orders",
                    "HEAD /",
                    "HEAD /cart",
                    "HEAD /checkout",
                    "HEAD /item/{itemId:int}",
                    "HEAD /user/login",
                    "HEAD /user/logout",
                    "HEAD /user/orders",
                    "POST /",
                    "POST /cart",
                    "POST /checkout",
                    "POST /item/{itemId:int}",
                    "POST /user/login",
                    "POST /user/logout",
                    "POST /user/orders",
                ],
                [
                    "OrderStatusChangedToCancelledIntegrationEvent",
                    "OrderStatusChangedToPaidIntegrationEvent",
                    "OrderStatusChangedToShippedIntegrationEvent",
                    "OrderStatusChangedToSubmittedIntegrationEvent",
                ],
                [
                    "factory x2",
                ],
                [
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Scoped eShop.WebApp.Services.BasketService -> eShop.WebApp.Services.BasketService",
                    "Scoped eShop.WebApp.Services.BasketState -> eShop.WebApp.Services.BasketState",
                    "Scoped eShop.WebApp.Services.LogOutService -> eShop.WebApp.Services.LogOutService",
                    "Scoped eShop.WebApp.Services.OrderingService -> eShop.WebApp.Services.OrderingService",
                    "Singleton eShop.WebApp.Services.OrderStatusNotificationService -> eShop.WebApp.Services.OrderStatusNotificationService",
                    "Singleton eShop.WebAppComponents.Services.IProductImageUrlProvider -> eShop.WebApp.Services.ProductImageUrlProvider",
                    "Transient [eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToCancelledIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToCancelledIntegrationEventHandler",
                    "Transient [eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToPaidIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToPaidIntegrationEventHandler",
                    "Transient [eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToShippedIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToShippedIntegrationEventHandler",
                    "Transient [eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToSubmittedIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> eShop.WebApp.Services.OrderStatus.IntegrationEvents.OrderStatusChangedToSubmittedIntegrationEventHandler",
                ],
                [
                    "eventlog.IntegrationEventLog",
                    "identity.AspNetRoleClaims",
                    "identity.AspNetRoles",
                    "identity.AspNetUserClaims",
                    "identity.AspNetUserLogins",
                    "identity.AspNetUserRoles",
                    "identity.AspNetUserTokens",
                    "identity.AspNetUsers",
                ]),
            ["WebhookClient"] = new(
                [
                    "* /_blazor",
                    "* /_blazor/disconnect/",
                    "* /_blazor/initializers/",
                    "* /_blazor/negotiate",
                    "* /_blazor/refresh",
                    "GET /",
                    "GET /Error",
                    "GET /_framework/opaque-redirect",
                    "GET /add-webhook",
                    "GET /login",
                    "OPTIONS /check",
                    "HEAD /",
                    "HEAD /Error",
                    "HEAD /add-webhook",
                    "HEAD /login",
                    "POST /",
                    "POST /Error",
                    "POST /add-webhook",
                    "POST /login",
                    "POST /logout",
                    "POST /webhook-received",
                ],
                [],
                [],
                [
                    "Singleton eShop.WebhookClient.Services.HooksRepository -> eShop.WebhookClient.Services.HooksRepository",
                    "Transient eShop.WebhookClient.Services.WebhooksClient -> factory/instance",
                ],
                []),
            ["Webhooks.API"] = new(
                [
                    "DELETE /api/webhooks/{id:int}",
                    "GET /api/webhooks/",
                    "GET /api/webhooks/{id:int}",
                    "GET /openapi/{documentName}.json",
                    "POST /api/webhooks/",
                ],
                [
                    "OrderStatusChangedToPaidIntegrationEvent",
                    "OrderStatusChangedToShippedIntegrationEvent",
                    "ProductPriceChangedIntegrationEvent",
                ],
                [
                    "factory x2",
                ],
                [
                    "Scoped eShop.WebApp.Data.ShopContext -> eShop.WebApp.Data.ShopContext",
                    "Transient Webhooks.API.Services.IGrantUrlTesterService -> Webhooks.API.Services.GrantUrlTesterService",
                    "Transient Webhooks.API.Services.IWebhooksRetriever -> Webhooks.API.Services.WebhooksRetriever",
                    "Transient Webhooks.API.Services.IWebhooksSender -> Webhooks.API.Services.WebhooksSender",
                    "Transient [Webhooks.API.IntegrationEvents.OrderStatusChangedToPaidIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> Webhooks.API.IntegrationEvents.OrderStatusChangedToPaidIntegrationEventHandler",
                    "Transient [Webhooks.API.IntegrationEvents.OrderStatusChangedToShippedIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> Webhooks.API.IntegrationEvents.OrderStatusChangedToShippedIntegrationEventHandler",
                    "Transient [Webhooks.API.IntegrationEvents.ProductPriceChangedIntegrationEvent] eShop.EventBus.Abstractions.IIntegrationEventHandler -> Webhooks.API.IntegrationEvents.ProductPriceChangedIntegrationEventHandler",
                ],
                [
                    "eventlog.IntegrationEventLog",
                    "webhooks.Subscriptions",
                ]),
        };
}
