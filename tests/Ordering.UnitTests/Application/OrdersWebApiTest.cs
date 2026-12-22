namespace eShop.Ordering.UnitTests.Application;

using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using eShop.Ordering.API.Application.Queries;
using Order = eShop.Ordering.API.Application.Queries.Order;
using NSubstitute.ExceptionExtensions;

// The queries of the API. What the commands answer (400, 500, what the order does not allow) is checked on PostgreSQL in
// the functional tests, where the commands are real
[TestClass]
public class OrdersWebApiTest
{
    private readonly IOrderQueries _orderQueriesMock = Substitute.For<IOrderQueries>();

    [TestMethod]
    public async Task Get_orders_of_the_user_of_the_token()
    {
        var fakeDynamicResult = new[] { new OrderSummary() }.AsEnumerable();
        _orderQueriesMock.GetOrdersFromUserAsync("buyer-1").Returns(Task.FromResult(fakeDynamicResult));
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "buyer-1")]));

        var result = await OrdersApi.GetOrdersByUserAsync(user, _orderQueriesMock);

        Assert.IsInstanceOfType<Ok<IEnumerable<OrderSummary>>>(result);
        Assert.AreSame(fakeDynamicResult, result.Value);
    }

    [TestMethod]
    public async Task Get_order_success()
    {
        var fakeDynamicResult = new Order();
        _orderQueriesMock.GetOrderAsync(123).Returns(Task.FromResult(fakeDynamicResult));

        var result = await OrdersApi.GetOrderAsync(123, _orderQueriesMock);

        Assert.IsInstanceOfType<Ok<Order>>(result.Result);
        Assert.AreSame(fakeDynamicResult, ((Ok<Order>)result.Result).Value);
    }

    [TestMethod]
    public async Task Get_order_fails()
    {
#pragma warning disable NS5003
        _orderQueriesMock.GetOrderAsync(Arg.Any<int>())
            .Throws(new KeyNotFoundException());
#pragma warning restore NS5003

        var result = await OrdersApi.GetOrderAsync(123, _orderQueriesMock);

        Assert.IsInstanceOfType<NotFound>(result.Result);
    }

    [TestMethod]
    public async Task Get_cardTypes_success()
    {
        var fakeDynamicResult = Enumerable.Empty<CardType>();
        _orderQueriesMock.GetCardTypesAsync().Returns(Task.FromResult(fakeDynamicResult));

        var result = await OrdersApi.GetCardTypesAsync(_orderQueriesMock);

        Assert.IsInstanceOfType<Ok<IEnumerable<CardType>>>(result);
        Assert.AreSame(fakeDynamicResult, result.Value);
    }
}
