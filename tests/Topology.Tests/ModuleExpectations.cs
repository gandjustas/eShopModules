namespace eShop.Topology.Tests;

/// <summary>
/// What a module has to give when its host loads it: a few of its routes, the tables it owns and the services that make it
/// work. It is not the whole list: a module that loses its routes, its tables or its services fails here, one that gains
/// a route does not. Routes are written without the prefix of the host.
/// </summary>
public sealed record ModuleExpectation(string[] Routes, string[] Tables, string[] Services);

public static class ModuleExpectations
{
    public static readonly IReadOnlyDictionary<string, ModuleExpectation> Modules =
        new Dictionary<string, ModuleExpectation>
        {
            ["Basket.API"] = new(
                ["POST /BasketApi.Basket/GetBasket", "POST /BasketApi.Basket/UpdateBasket", "POST /BasketApi.Basket/DeleteBasket"],
                [],
                ["IBasketRepository -> RedisBasketRepository", "IBasketService -> LocalBasketService"]),
            ["Catalog.API"] = new(
                ["GET /api/catalog/items", "GET /api/catalog/catalogbrands", "DELETE /api/catalog/items/{id:int}"],
                ["catalog.Catalog", "catalog.CatalogBrand", "catalog.CatalogType"],
                ["IStockService -> LocalStockService"]),
            ["Identity.API"] = new(
                ["* /Home/Index/{id?}", "* /Diagnostics/Index/{id?}"],
                ["identity.AspNetUsers", "identity.AspNetRoles"],
                []),
            ["OrderProcessor"] = new(
                [],
                [],
                ["IHostedService -> GracePeriodManagerService"]),
            ["Ordering.API"] = new(
                ["GET /api/orders/", "POST /api/orders/", "PUT /api/orders/cancel", "PUT /api/orders/ship"],
                ["ordering.buyers", "ordering.orders", "ordering.orderItems", "ordering.paymentmethods", "ordering.requests"],
                ["IOrderingService -> LocalOrderingService", "OrderCommands -> OrderCommands"]),
            ["PaymentProcessor"] = new(
                [],
                [],
                ["IPaymentService -> PaymentService"]),
            ["WebApp"] = new(
                ["GET /", "* /_blazor"],
                ["identity.AspNetUsers"],
                ["IOrderStatusListener -> OrderStatusListener"]),
            ["WebhookClient"] = new(
                ["GET /", "* /_blazor"],
                [],
                []),
            ["Webhooks.API"] = new(
                ["GET /api/webhooks/", "POST /api/webhooks/", "DELETE /api/webhooks/{id:int}"],
                ["webhooks.Subscriptions", "webhooks.Deliveries"],
                ["IWebhookEvents -> WebhookEvents", "IWebhooksSender -> WebhooksSender"]),
        };
}
