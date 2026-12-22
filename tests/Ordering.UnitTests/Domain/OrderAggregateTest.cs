namespace eShop.Ordering.UnitTests.Domain;

using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;
using eShop.Ordering.UnitTests.Domain;

[TestClass]
public class OrderAggregateTest
{
    public OrderAggregateTest()
    { }

    [TestMethod]
    public void Create_order_item_success()
    {
        //Arrange    
        var productId = 1;
        var productName = "FakeProductName";
        var unitPrice = 12;
        var discount = 15;
        var pictureUrl = "FakeUrl";
        var units = 5;

        //Act 
        var fakeOrderItem = new OrderItem(productId, productName, unitPrice, discount, pictureUrl, units);

        //Assert
        Assert.IsNotNull(fakeOrderItem);
    }

    [TestMethod]
    public void Invalid_number_of_units()
    {
        //Arrange    
        var productId = 1;
        var productName = "FakeProductName";
        var unitPrice = 12;
        var discount = 15;
        var pictureUrl = "FakeUrl";
        var units = -1;

        //Act - Assert
        Assert.ThrowsExactly<OrderingDomainException>(() => new OrderItem(productId, productName, unitPrice, discount, pictureUrl, units));
    }

    [TestMethod]
    public void Invalid_total_of_order_item_lower_than_discount_applied()
    {
        //Arrange    
        var productId = 1;
        var productName = "FakeProductName";
        var unitPrice = 12;
        var discount = 15;
        var pictureUrl = "FakeUrl";
        var units = 1;
        
        //Act - Assert
        Assert.ThrowsExactly<OrderingDomainException>(() => new OrderItem(productId, productName, unitPrice, discount, pictureUrl, units));       
    }

    [TestMethod]
    public void Invalid_discount_setting()
    {
        //Arrange    
        var productId = 1;
        var productName = "FakeProductName";
        var unitPrice = 12;
        var discount = 15;
        var pictureUrl = "FakeUrl";
        var units = 5;

        //Act 
        var fakeOrderItem = new OrderItem(productId, productName, unitPrice, discount, pictureUrl, units);

        //Assert
        Assert.ThrowsExactly<OrderingDomainException>(() => fakeOrderItem.SetNewDiscount(-1));
    }

    [TestMethod]
    public void Invalid_units_setting()
    {
        //Arrange    
        var productId = 1;
        var productName = "FakeProductName";
        var unitPrice = 12;
        var discount = 15;
        var pictureUrl = "FakeUrl";
        var units = 5;

        //Act 
        var fakeOrderItem = new OrderItem(productId, productName, unitPrice, discount, pictureUrl, units);

        //Assert
        Assert.ThrowsExactly<OrderingDomainException>(() => fakeOrderItem.AddUnits(-1));
    }

    [TestMethod]
    public void when_add_two_times_on_the_same_item_then_the_total_of_order_should_be_the_sum_of_the_two_items()
    {
        var address = new AddressBuilder().Build();
        var order = new OrderBuilder(address)
            .AddOne(1, "cup", 10.0m, 0, string.Empty)
            .AddOne(1, "cup", 10.0m, 0, string.Empty)
            .Build();

        Assert.AreEqual(20.0m, order.GetTotal());
    }

    [TestMethod]
    public void A_submitted_order_is_taken_to_be_paid_once()
    {
        var order = NewOrder();
        var now = DateTime.UtcNow;

        Assert.IsTrue(order.StartPayment(now, TimeSpan.FromMinutes(2)));
        Assert.AreEqual(OrderStatus.PaymentPending, order.OrderStatus);
        Assert.AreEqual(now, order.PaymentStartedAt);

        // Another worker that comes while the payment is under way does not take it
        Assert.IsFalse(order.StartPayment(now.AddMinutes(1), TimeSpan.FromMinutes(2)));
        Assert.AreEqual(now, order.PaymentStartedAt);
    }

    [TestMethod]
    public void An_order_whose_payment_was_never_recorded_is_taken_again_when_the_lease_has_ended()
    {
        var order = NewOrder();
        var now = DateTime.UtcNow;
        order.StartPayment(now, TimeSpan.FromMinutes(2));

        Assert.IsTrue(order.StartPayment(now.AddMinutes(3), TimeSpan.FromMinutes(2)));
        Assert.AreEqual(OrderStatus.PaymentPending, order.OrderStatus);
        Assert.AreEqual(now.AddMinutes(3), order.PaymentStartedAt);
    }

    [TestMethod]
    public void An_order_is_paid_when_the_payment_is_recorded_and_not_before()
    {
        var order = NewOrder();
        Assert.IsFalse(order.SetPaidStatus());
        Assert.AreEqual(OrderStatus.Submitted, order.OrderStatus);

        order.StartPayment(DateTime.UtcNow, TimeSpan.FromMinutes(2));
        Assert.IsTrue(order.SetPaidStatus());
        Assert.AreEqual(OrderStatus.Paid, order.OrderStatus);

        Assert.IsFalse(order.SetPaidStatus());
        Assert.IsFalse(order.StartPayment(DateTime.UtcNow.AddHours(1), TimeSpan.FromMinutes(2)));
    }

    [TestMethod]
    public void An_order_whose_payment_is_under_way_can_be_cancelled_and_then_cannot_be_paid()
    {
        var order = NewOrder();
        order.StartPayment(DateTime.UtcNow, TimeSpan.FromMinutes(2));

        order.SetCancelledStatus();

        Assert.AreEqual(OrderStatus.Cancelled, order.OrderStatus);
        Assert.IsFalse(order.SetPaidStatus());
        Assert.IsFalse(order.StartPayment(DateTime.UtcNow.AddHours(1), TimeSpan.FromMinutes(2)));
    }

    private static Order NewOrder() => new(new Address("street", "city", "state", "country", "zipcode"));
}
