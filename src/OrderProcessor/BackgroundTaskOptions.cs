namespace eShop.OrderProcessor;

internal class BackgroundTaskOptions
{
    /// <summary>How long a submitted order waits before it is paid: the time to change one's mind.</summary>
    public TimeSpan GracePeriod { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How long the worker waits between its looks for the orders that waited long enough.</summary>
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromSeconds(30);
}
