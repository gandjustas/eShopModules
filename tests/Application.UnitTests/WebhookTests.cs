using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Webhooks.API.Extensions;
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

    // The host gives every client the standard resilience, which retries a POST: a hook that is refused is posted again and again
    [TestMethod]
    public async Task TheStandardResilienceOfTheHostRetriesAPostOfAnotherClient()
    {
        var handler = new CountingHandler(HttpStatusCode.InternalServerError);
        using var provider = HostLikeServices(handler, "another-client");

        using var response = await provider.GetRequiredService<IHttpClientFactory>().CreateClient("another-client")
            .PostAsync("https://receiver.test/hook", new StringContent("{}"), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.IsGreaterThan(1, handler.Calls);
    }

    // The worker of the deliveries is the only one that retries a hook
    [TestMethod]
    public async Task AHookThatIsRefusedIsPostedOnceAndTheWorkerRetriesIt()
    {
        var handler = new CountingHandler(HttpStatusCode.InternalServerError);
        using var provider = HostLikeServices(handler, WebhooksSender.ClientName);

        var taken = await provider.GetRequiredService<IWebhooksSender>()
            .SendAsync("https://receiver.test/hook", "token", "{}", TestContext.CancellationToken);

        Assert.IsFalse(taken);
        Assert.AreEqual(1, handler.Calls);
    }

    // What the host does for every client, and what the module does for its own, with a handler that counts in place of the network
    private static ServiceProvider HostLikeServices(CountingHandler handler, string client)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler(options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            options.Retry.UseJitter = false;
        }));
        services.AddWebhooksSender();
        services.AddHttpClient(client).ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider();
    }

    private sealed class CountingHandler(HttpStatusCode answer) : HttpMessageHandler
    {
        private int _calls;

        public int Calls => Volatile.Read(ref _calls);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            return Task.FromResult(new HttpResponseMessage(answer));
        }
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
