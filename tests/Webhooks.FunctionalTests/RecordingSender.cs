using System.Collections.Concurrent;

namespace eShop.Webhooks.FunctionalTests;

/// <summary>The clients the tests of the deliveries send to.</summary>
public sealed class RecordingSender : IWebhooksSender
{
    public ConcurrentQueue<string> Calls { get; } = new();

    /// <summary>What the client of the address answers: true when it takes the hook.</summary>
    public Func<string, Task<bool>> Answer { get; set; } = _ => Task.FromResult(true);

    public async Task<bool> SendAsync(string destUrl, string token, string json, CancellationToken cancellationToken)
    {
        Calls.Enqueue(destUrl);
        return await Answer(destUrl);
    }

    public void Reset()
    {
        Calls.Clear();
        Answer = _ => Task.FromResult(true);
    }
}
