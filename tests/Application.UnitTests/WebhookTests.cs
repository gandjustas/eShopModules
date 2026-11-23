using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Webhooks.API.Model;
using Webhooks.API.Services;

namespace eShop.Application.UnitTests;

[TestClass]
public class WebhookTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void SubscriptionRequestRejectsInvalidUrlsAndEvent()
    {
        var request = new WebhookSubscriptionRequest
        {
            Url = "not-a-url",
            GrantUrl = "also-not-a-url",
            Event = "not-an-event"
        };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(request, new ValidationContext(request), results, true);

        Assert.IsFalse(valid);
        Assert.HasCount(3, results);
    }

    [TestMethod]
    public async Task SenderPostsPayloadAndTokenToTheReceiver()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = CreateSender(handler);

        var taken = await sender.SendAsync("https://receiver.test/hook", "token", "{\"Type\":\"OrderPaid\"}", TestContext.CancellationToken);

        Assert.IsTrue(taken);
        Assert.HasCount(1, handler.Requests);
        var request = handler.Requests[0];
        Assert.AreEqual(HttpMethod.Post, request.Method);
        Assert.AreEqual("https://receiver.test/hook", request.Uri);
        Assert.AreEqual("token", request.Token);
    }

    [TestMethod]
    public async Task SenderPostsTheHookAsItIs()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = CreateSender(handler);

        await sender.SendAsync("https://receiver.test/hook", null!, "{\"Type\":\"OrderPaid\"}", TestContext.CancellationToken);

        Assert.AreEqual("{\"Type\":\"OrderPaid\"}", handler.Requests.Single().Body);
        Assert.IsNull(handler.Requests.Single().Token);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.InternalServerError)]
    [DataRow(HttpStatusCode.NotFound)]
    public async Task SenderSaysWhenTheReceiverDoesNotTakeTheHook(HttpStatusCode answer)
    {
        var sender = CreateSender(new RecordingHandler(answer));

        var taken = await sender.SendAsync("https://receiver.test/hook", "token", "{}", TestContext.CancellationToken);

        Assert.IsFalse(taken);
    }

    private static WebhooksSender CreateSender(HttpMessageHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(new HttpClient(handler));
        return new WebhooksSender(factory, NullLogger<WebhooksSender>.Instance);
    }

    private sealed record Posted(HttpMethod Method, string Uri, string? Token, string Body);

    private sealed class RecordingHandler(HttpStatusCode answer) : HttpMessageHandler
    {
        public List<Posted> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var token = request.Headers.TryGetValues("X-eshop-whtoken", out var values) ? values.Single() : null;
            Requests.Add(new Posted(request.Method, request.RequestUri!.ToString(), token, await request.Content!.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(answer);
        }
    }
}
