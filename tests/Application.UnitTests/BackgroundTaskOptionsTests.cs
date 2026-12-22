using eShop.OrderProcessor;
using Microsoft.Extensions.Configuration;

namespace eShop.Application.UnitTests;

[TestClass]
public class BackgroundTaskOptionsTests
{
    [TestMethod]
    public void WithoutSettingsTheWorkerWaitsAMinuteAndLooksTwiceAMinute()
    {
        var options = Bind(new Dictionary<string, string?>());

        Assert.AreEqual(TimeSpan.FromMinutes(1), options.GracePeriod);
        Assert.AreEqual(TimeSpan.FromSeconds(30), options.CheckInterval);
    }

    [TestMethod]
    public void TheSettingsAreTimesAsTheHostAndTheAppHostWriteThem()
    {
        var options = Bind(new Dictionary<string, string?>
        {
            ["BackgroundTaskOptions:GracePeriod"] = "00:00:00",
            ["BackgroundTaskOptions:CheckInterval"] = "00:00:01",
        });

        Assert.AreEqual(TimeSpan.Zero, options.GracePeriod);
        Assert.AreEqual(TimeSpan.FromSeconds(1), options.CheckInterval);
    }

    private static BackgroundTaskOptions Bind(Dictionary<string, string?> settings)
    {
        var options = new BackgroundTaskOptions();
        new ConfigurationBuilder().AddInMemoryCollection(settings).Build()
            .GetSection(nameof(BackgroundTaskOptions)).Bind(options);
        return options;
    }
}
