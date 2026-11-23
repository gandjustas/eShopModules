using eShop.PaymentProcessor;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace eShop.Application.UnitTests;

[TestClass]
public class PaymentProcessorTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task PaysWithTheConfiguredOutcome(bool paymentSucceeded)
    {
        var options = Substitute.For<IOptionsMonitor<PaymentOptions>>();
        options.CurrentValue.Returns(new PaymentOptions { PaymentSucceeded = paymentSucceeded });
        var payments = new PaymentService(options, NullLogger<PaymentService>.Instance);

        var paid = await payments.PayAsync(42, "order-42");

        Assert.AreEqual(paymentSucceeded, paid);
    }
}
