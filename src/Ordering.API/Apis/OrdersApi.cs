using System.Security.Claims;
using eShop.Contracts.Ordering;
using Microsoft.AspNetCore.Http.HttpResults;
using CardType = eShop.Ordering.API.Application.Queries.CardType;
using Order = eShop.Ordering.API.Application.Queries.Order;

internal static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders").HasApiVersion(1.0);

        api.MapPut("/cancel", CancelOrderAsync);
        api.MapPut("/ship", ShipOrderAsync);
        api.MapGet("{orderId:int}", GetOrderAsync);
        api.MapGet("/", GetOrdersByUserAsync);
        api.MapGet("/cardtypes", GetCardTypesAsync);
        api.MapPost("/", CreateOrderAsync);

        return api;
    }

    // What is wrong with the request is the caller's to know: a validation error, an empty request id, an order that does not
    // allow the change. Anything else is a failure of the service and ends as a 500
    public static async Task<Results<Ok, BadRequest<string>, ProblemHttpResult>> CancelOrderAsync(
        [FromHeader(Name = "x-requestid")] Guid requestId,
        CancelOrderCommand command,
        OrderCommands commands)
    {
        try
        {
            return await commands.CancelOrderAsync(command.OrderNumber, requestId)
                ? TypedResults.Ok()
                : TypedResults.Problem(detail: "Cancel order failed to process.", statusCode: 500);
        }
        catch (OrderingDomainException ex)
        {
            return TypedResults.BadRequest(ex.Message);
        }
    }

    public static async Task<Results<Ok, BadRequest<string>, ProblemHttpResult>> ShipOrderAsync(
        [FromHeader(Name = "x-requestid")] Guid requestId,
        ShipOrderCommand command,
        OrderCommands commands)
    {
        try
        {
            return await commands.ShipOrderAsync(command.OrderNumber, requestId)
                ? TypedResults.Ok()
                : TypedResults.Problem(detail: "Ship order failed to process.", statusCode: 500);
        }
        catch (OrderingDomainException ex)
        {
            return TypedResults.BadRequest(ex.Message);
        }
    }

    public static async Task<Results<Ok<Order>, NotFound>> GetOrderAsync(int orderId, IOrderQueries queries)
    {
        try
        {
            var order = await queries.GetOrderAsync(orderId);
            return TypedResults.Ok(order);
        }
        catch
        {
            return TypedResults.NotFound();
        }
    }

    public static async Task<Ok<IEnumerable<OrderSummary>>> GetOrdersByUserAsync(ClaimsPrincipal user, IOrderQueries queries)
    {
        var userId = user.FindFirst("sub")?.Value;
        var orders = await queries.GetOrdersFromUserAsync(userId);
        return TypedResults.Ok(orders);
    }

    public static async Task<Ok<IEnumerable<CardType>>> GetCardTypesAsync(IOrderQueries orderQueries)
    {
        var cardTypes = await orderQueries.GetCardTypesAsync();
        return TypedResults.Ok(cardTypes);
    }

    public static async Task<Results<Ok, BadRequest<string>>> CreateOrderAsync(
        [FromHeader(Name = "x-requestid")] Guid requestId,
        CreateOrderRequest request,
        OrderCommands commands)
    {
        try
        {
            await commands.CreateOrderAsync(request, requestId);
            return TypedResults.Ok();
        }
        catch (OrderingDomainException ex)
        {
            return TypedResults.BadRequest(ex.Message);
        }
    }
}
